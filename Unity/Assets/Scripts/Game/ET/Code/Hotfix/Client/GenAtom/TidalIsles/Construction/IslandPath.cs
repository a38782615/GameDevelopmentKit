using Unity.Mathematics;
using static ET.Client.IslandSite;

namespace ET.Client
{
    public static class IslandPath
    {
        private const int Step = Size / 4;
        private const int EndpointRange = Size * 2;
        private const int Pitch = TidalWorld.Width / Step + 1;
        private const int Height = TidalWorld.Height / Step + 1;
        private const int MaxNodes = 8192;
        private const float Reach = 42;

        public static void Stop(this IslandSurvivor p)
        {
            p.Moving = false;
            p.Target = -1;
            p.WorkTime = p.ActionTime = 0;
            p.Pose = IslandPose.Idle;
            if (p.Site == null) return;
            p.Site.Route.Points.Clear();
            p.Site.Route.Cursor = 0;
        }

        public static bool CanGatherAt(this IslandSurvivor p, float2 point, int target)
        {
            float2 at = p.Site.Centers[target];
            float range = math.max(Reach, p.Site.Radii[target].x + PlayerRadius + 5);
            return math.distancesq(point, at) <= range * range && p.Clear(point, at, 1, target);
        }

        private static float2 Point(int key) => new float2(key % Pitch - Pitch / 2, key / Pitch - Height / 2) * Step;

        private static void Place(this IslandRoute path, int slot, int key)
        {
            path.Heap[slot] = key;
            IslandNode n = path.Nodes[key];
            n.HeapIndex = slot;
            path.Nodes[key] = n;
        }

        // 编辑器和热更运行时共用同一个可复用的最小堆，不为路径上的每个格子创建对象。
        private static void Offer(this IslandRoute path, int key, int previous, float distance, float estimate)
        {
            int slot;
            if (path.Nodes.TryGetValue(key, out var old))
            {
                if (old.HeapIndex < 0 || old.Distance <= distance) return;
                slot = old.HeapIndex;
            }
            else
            {
                slot = path.Heap.Count;
                path.Heap.Add(key);
            }
            float score = distance + estimate;
            path.Nodes[key] = new IslandNode { Previous = previous, Distance = distance, Score = score };
            while (slot > 0)
            {
                int parent = (slot - 1) / 2;
                int candidate = path.Heap[parent];
                if (path.Nodes[candidate].Score <= score) break;
                path.Place(slot, candidate);
                slot = parent;
            }
            path.Place(slot, key);
        }

        private static int Pop(this IslandRoute path)
        {
            int key = path.Heap[0];
            IslandNode visited = path.Nodes[key];
            visited.HeapIndex = -1;
            path.Nodes[key] = visited;
            int end = path.Heap.Count - 1;
            int last = path.Heap[end];
            path.Heap.RemoveAt(end);
            if (end == 0) return key;
            float score = path.Nodes[last].Score;
            int slot = 0;
            while (slot * 2 + 1 < end)
            {
                int child = 2 * slot + 1;
                if (child + 1 < end && path.Nodes[path.Heap[child + 1]].Score < path.Nodes[path.Heap[child]].Score) child++;
                if (path.Nodes[path.Heap[child]].Score >= score) break;
                path.Place(slot, path.Heap[child]);
                slot = child;
            }
            path.Place(slot, last);
            return key;
        }

        private static bool Finish(this IslandSurvivor p, int key)
        {
            IslandRoute route = p.Site.Route;
            var points = route.Points;
            if (p.Target < 0) points.Add(p.Destination);
            while (key >= 0)
            {
                points.Add(Point(key));
                key = route.Nodes[key].Previous;
            }
            points.Reverse();
            // 折线在确认整段可通行后才拉直，斜线不能从墙角穿过去。
            float2 anchor = p.Position;
            int count = 0;
            for (int i = 0; i < points.Count; i++)
            {
                if (i + 1 < points.Count && p.Clear(anchor, points[i + 1])) continue;
                anchor = points[i];
                points[count++] = anchor;
            }
            points.RemoveRange(count, points.Count - count);
            return true;
        }

        private static bool Search(this IslandSurvivor p)
        {
            IslandRoute route = p.Site.Route;
            float2 goal = p.Destination;
            float2 from = p.Position;
            route.Nodes.Clear();
            route.Heap.Clear();
            // 不把整片室外送入 A* 搜索一个门已关上的房间。0 与 -1 都代表室外。
            var regions = p.Site.Regions;
            if (math.max(0, regions[IslandCollision.Cell(from)]) != math.max(0, regions[IslandCollision.Cell(goal)]))
                return false;
            if (p.Target < 0 && !p.Clear(goal, goal)) return false;
            if (p.Target >= 0 && p.CanGatherAt(from, p.Target)) return true;
            float2 direct = goal;
            if (p.Target >= 0)
            {
                float reach = math.max(Reach, p.Site.Radii[p.Target].x + PlayerRadius + 5);
                direct -= math.normalizesafe(goal - from) * (reach - .1f);
            }
            if (p.Clear(from, direct) && (p.Target < 0 || p.CanGatherAt(direct, p.Target)))
            {
                route.Points.Add(direct);
                return true;
            }

            int2 start = (int2)math.round(from / Step) + new int2(Pitch / 2, Height / 2);
            // 墙边的狭缝可能比一个网格还窄。必要时逐圈找能从真实坐标直达的起步点。
            for (int ring = 1; ring <= EndpointRange / Step && route.Heap.Count == 0; ring++)
            {
                for (int y = start.y - ring; y <= start.y + ring; y++)
                {
                    for (int x = start.x - ring; x <= start.x + ring; x++)
                    {
                        if (ring > 1 && math.max(math.abs(x - start.x), math.abs(y - start.y)) < ring) continue;
                        if (x < 2 || y < 2 || x >= Pitch - 2 || y >= Height - 2) continue;
                        int k = x + y * Pitch;
                        float2 pos = Point(k);
                        if (p.Clear(from, pos)) route.Offer(k, -1, math.distance(from, pos), math.distance(pos, goal));
                    }
                }
            }

            while (route.Heap.Count != 0 && route.Nodes.Count < MaxNodes)
            {
                int key = route.Pop();
                float2 at = Point(key);
                float gap = math.cmax(math.abs(at - goal));
                if (p.Target >= 0 ? p.CanGatherAt(at, p.Target) : gap <= EndpointRange && p.Clear(at, goal))
                    return p.Finish(key);
                float distance = route.Nodes[key].Distance;
                for (int n = 0; n < 9; n++)
                {
                    if (n == 4) continue;
                    int dx = n % 3 - 1, dy = n / 3 - 1;
                    int next = key + dx + dy * Pitch;
                    int x = next % Pitch, y = next / Pitch;
                    if (x < 2 || x >= Pitch - 2 || y < 2 || y >= Height - 2) continue;
                    float cost = distance + (dx != 0 && dy != 0 ? Step * 1.414214f : Step);
                    if (route.Nodes.TryGetValue(next, out var old) && (old.HeapIndex < 0 || cost >= old.Distance)) continue;
                    float2 pos = Point(next);
                    if (!p.Clear(at, pos)) continue;
                    // 轻度加权的八方向距离，避免跨岛长路径扩张到整个海域。
                    float2 d = math.abs(pos - goal);
                    route.Offer(next, key, cost, 1.1f * (math.cmax(d) + math.cmin(d) * .414214f));
                }
            }
            return false;
        }

        public static bool Navigate(this IslandSurvivor p, float2 target, int index = -1, bool retry = false)
        {
            IslandRoute route = p.Site.Route;
            p.Stop();
            route.Replans = retry ? route.Replans + 1 : 0;
            route.Revision = p.Site.Revision;
            if (route.Replans > 3 || (index >= 0 && p.Absent(index))) return false;
            p.Target = index;
            p.Destination = index >= 0 ? p.Site.Centers[index] : IslandCollision.Limit(target);
            if (!p.Search())
            {
                p.Target = -1;
                return false;
            }
            p.Moving = true;
            return true;
        }

        public static bool RouteIsClear(this IslandSurvivor p)
        {
            IslandRoute route = p.Site.Route;
            if (route.Revision == p.Site.Revision) return true;
            route.Revision = p.Site.Revision;
            if (p.Target >= 0 && p.Absent(p.Target)) return false;
            float2 previous = p.Position;
            for (int i = route.Cursor; i < route.Points.Count; i++)
            {
                float2 next = route.Points[i];
                if (!p.Clear(previous, next)) return false;
                previous = next;
            }
            return true;
        }
    }
}
