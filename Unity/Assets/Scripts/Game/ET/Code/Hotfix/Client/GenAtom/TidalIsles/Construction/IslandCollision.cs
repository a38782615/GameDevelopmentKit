using System.Collections.Generic;
using Unity.Mathematics;
using static ET.Client.IslandSite;
using static ET.Client.TidalKind;

namespace ET.Client
{
    public static class IslandCollision
    {
        // 地图坐标的正 Y 向下。碰撞只取脚底，树冠、帆和人物头部可以互相遮挡。
        public static int Cell(float2 point)
        {
            int x = (int)math.floor(point.x / Size) + Columns / 2;
            int y = (int)math.floor(point.y / Size) + Rows / 2;
            return At(x, y);
        }

        public static int At(int x, int y) => (uint)x < Columns && (uint)y < Rows ? x + y * Columns : -1;

        public static float2 Center(int cell) =>
            new float2(cell % Columns - Columns / 2, cell / Columns - Rows / 2) * Size + Half;

        public static float2 Limit(float2 point) =>
            math.clamp(point, new float2(-TidalWorld.Width, -TidalWorld.Height) * .5f + PlayerRadius,
                new float2(TidalWorld.Width, TidalWorld.Height) * .5f - PlayerRadius);

        private static float2 Footprint(TidalItem item)
        {
            float2 radius = item.Kind switch
            {
                Palm => new float2(14, 9),
                Tree => new float2(17, 11),
                Mangrove => new float2(23, 14),
                Bamboo => new float2(19, 11),
                Rock or Ore => new float2(34, 17),
                Limpet => new float2(21, 11),
                Chest => new float2(26, 14),
                Pool => new float2(42, 19),
                Reef => new float2(25, 14),
                Wreck => new float2(50, 19),
                Boat => new float2(64, 20),
                Barrel => new float2(19, 12),
                Wood => new float2(23, 8),
                Shoal => new float2(24, 12),
                Berry => new float2(18, 11),
                Reed or Grass or Kelp => new float2(12, 7),
                Jelly or Crab or Mussel => new float2(12, 8),
                Burrow or Sprout => new float2(10, 6),
                Coconut or Bloom or Cap => new float2(8, 5),
                _ => new float2(7, 4)
            };
            return radius * (float)item.Size;
        }

        public static void EnterWorld(this IslandSurvivor p, TidalWorld world)
        {
            p.Climate = IslandWeather.Begin(world.Seed);
            int count = world.Items.Count;
            var site = p.Site = new IslandSite { World = world, Centers = new float2[count], Radii = new float2[count] };
            site.Covered = new bool[count];
            for (int i = 0; i < count; i++)
            {
                TidalItem item = world.Items[i];
                float2 center = site.Centers[i] = new float2((float)item.X, (float)item.Y);
                float2 extent = site.Radii[i] = Footprint(item);
                if (item.Kind == Crab)
                {
                    site.Crabs.Add(i);
                    extent.x += CrabRange;
                }
                // 复用按 Y 排序的物件索引。独立散列不会推进地图或天气的随机序列。
                else if (item.Kind == Jelly && world.Level[TidalSampling.Index(item.X, item.Y)] < 0)
                    site.Jellies.Add(i);
                else if (item.Kind is Grass or Reed or Bloom or Berry or Sprout or Bamboo &&
                    math.hash(new uint2((uint)world.Seed, (uint)i)) % 6 == 0 &&
                    world.Level[TidalSampling.Index(item.X, item.Y)] >= 0)
                    site.FireflyPlants.Add(i);
                int first = Cell(Limit(center - extent));
                int last = Cell(Limit(center + extent));
                for (int y = first / Columns; y <= last / Columns; y++)
                {
                    for (int x = first % Columns; x <= last % Columns; x++)
                    {
                        int cell = x + y * Columns;
                        (site.Nearby[cell] ??= new List<int>(2)).Add(i);
                    }
                }
            }

            // 部分种子的 HTML 起点正落在物件上，只调整角色落脚点，保留航图坐标。
            if (p.Clear(p.Position, p.Position)) return;
            for (int ring = 1; ring <= 32; ring++)
            {
                for (int i = 0; i < 16; i++)
                {
                    math.sincos(i * math.PI / 8, out float sin, out float cos);
                    float2 test = Limit(p.Position + new float2(cos, sin) * (ring * 5));
                    if (world.Level[TidalSampling.Index(test.x, test.y)] < 0 || !p.Clear(test, test)) continue;
                    p.Position = test;
                    return;
                }
            }
        }

        public static bool Absent(this IslandSurvivor p, int index) =>
            p.Site.Covered[index] || p.Harvested.ContainsKey(index);

        public static bool FitsCell(float2 point, float2 radius, int cell)
        {
            float2 q = math.max(math.abs(point - Center(cell)) - Half, 0) / radius;
            return math.lengthsq(q) < 1;
        }

        public static bool AtDoor(this IslandSurvivor p, int cell) =>
            math.all(math.abs(p.Position - Center(cell)) < Half + PlayerRadius);

        public static bool CanReturn(this IslandSurvivor p, int id)
        {
            IslandSite site = p.Site;
            float2 pos = site.Centers[id], r = site.Radii[id];
            if (math.lengthsq((pos - p.Position) / (r + PlayerRadius)) < 1.001f) return false;
            int first = Cell(Limit(pos - r)), last = Cell(Limit(pos + r));
            for (int y = first / Columns; y <= last / Columns; y++)
            {
                for (int x = first % Columns; x <= last % Columns; x++)
                {
                    int cell = x + y * Columns;
                    if ((site.Blocks[cell] != IslandBlock.Empty || site.Areas[cell] > 0 || site.Fires.ContainsKey(cell)) &&
                        FitsCell(pos, r, cell)) return false;
                    var nearby = site.Nearby[cell];
                    if (nearby == null) continue;
                    foreach (int n in nearby)
                    {
                        if (id == n || site.World.Items[n].Kind != Crab || p.Absent(n)) continue;
                        if (math.lengthsq((site.Centers[n] - pos) / (r + site.Radii[n])) < 1) return false;
                    }
                }
            }
            return true;
        }

        internal static int RestoreGround(this IslandSurvivor p)
        {
            var site = p.Site;
            int count = 0;
            for (int i = site.Waiting.Count - 1; i >= 0; i--)
            {
                int id = site.Waiting[i];
                if (!p.CanReturn(id)) continue;
                site.Covered[id] = false;
                site.Waiting.RemoveAt(i);
                count++;
            }
            return count;
        }

        public static void UpdateCrabs(this IslandSurvivor p, float time)
        {
            IslandSite site = p.Site;
            foreach (int index in site.Crabs)
            {
                if (p.Absent(index)) continue;
                TidalItem item = site.World.Items[index];
                float2 current = site.Centers[index];
                float x = (float)item.X + CrabRange * math.sin((float)item.Phase + time * .84f + math.sin(time * 1.68f) * .48f);
                float2 next = current + new float2(math.clamp(x - current.x, -1.4f, 1.4f), 0);
                if (site.World.Level[TidalSampling.Index(next.x, next.y)] < 6) continue;
                float2 r = site.Radii[index];
                if (math.lengthsq((next - p.Position) / (PlayerRadius + r)) < 1.002f) continue;
                if (p.Clear(current, next, r.x, index)) site.Centers[index] = next;
            }
        }

        // 在单位椭圆空间求线段首次接触点。法线按半径逆变换后用于贴边滑动。
        private static void Ellipse(float2 q, float2 delta, float2 radius, ref float time, ref float2 normal)
        {
            q /= radius;
            float2 v = delta / radius;
            float c = math.lengthsq(q) - 1;
            float b = math.dot(q, v);
            if (c < -.0001f)
            {
                time = 0;
                normal = math.normalizesafe(q / radius);
                return;
            }
            if (b >= 0) return;
            float a = math.lengthsq(v);
            float discriminant = b * b - a * c;
            if (discriminant <= 0 || a <= 1e-12f) return;
            float t = math.max(0, c / (-b + math.sqrt(discriminant)));
            if (t >= time) return;
            time = t;
            normal = math.normalizesafe((q + v * t) / radius);
        }

        private static void Wall(float2 q, float2 delta, float extent, ref float time, ref float2 normal)
        {
            float enter = -1e8f, leave = 1e8f;
            int axis = 0;
            for (int i = 0; i < 2; i++)
            {
                if (math.abs(delta[i]) < 1e-6f)
                {
                    if (math.abs(q[i]) >= extent) return;
                    continue;
                }
                float a = (-extent - q[i]) / delta[i];
                float b = (extent - q[i]) / delta[i];
                float near = math.min(a, b);
                if (near > enter)
                {
                    enter = near;
                    axis = i;
                }
                leave = math.min(leave, math.max(a, b));
            }
            if (leave <= 0 || enter >= leave || enter >= time) return;
            time = math.max(0, enter);
            normal = default;
            normal[axis] = -math.sign(delta[axis]);
        }

        private static float Sweep(this IslandSurvivor p, float2 from, float2 delta, float radius, int ignore, out float2 normal)
        {
            IslandSite site = p.Site;
            normal = default;
            float time = 1.00001f;
            int first = Cell(Limit(math.min(from, from + delta) - radius));
            int last = Cell(Limit(math.max(from, from + delta) + radius));
            for (int y = first / Columns; y <= last / Columns; y++)
            {
                for (int x = first % Columns; x <= last % Columns; x++)
                {
                    int cell = x + y * Columns;
                    if (site.Blocks[cell] is IslandBlock.Brick or IslandBlock.Door)
                        Wall(from - Center(cell), delta, Half + radius, ref time, ref normal);
                    else if (site.Fires.Count > 0 && site.Fires.ContainsKey(cell))
                        Ellipse(from - Center(cell), delta, new float2(18, 12) + radius, ref time, ref normal);
                    List<int> items = site.Nearby[cell];
                    if (items == null) continue;
                    foreach (int i in items)
                    {
                        if (i == ignore || p.Absent(i)) continue;
                        Ellipse(from - site.Centers[i], delta, site.Radii[i] + radius, ref time, ref normal);
                    }
                }
            }
            return time;
        }

        public static bool Clear(this IslandSurvivor p, float2 from, float2 to, float radius = PlayerRadius, int ignore = -1)
        {
            // 长距离点击分段做宽相检测，避免扫描斜跨全图的包围盒。
            int steps = math.max(1, (int)math.ceil(math.cmax(math.abs(to - from)) / (Size * 2)));
            float2 stride = (to - from) / steps;
            for (int i = 0; i < steps; i++)
                if (p.Sweep(from + stride * i, stride, radius, ignore, out _) <= 1) return false;
            return true;
        }

        public static float2 Slide(this IslandSurvivor p, float2 delta)
        {
            float2 pos = p.Position;
            delta = Limit(pos + delta) - pos;
            for (int n = 0; n < 3 && math.lengthsq(delta) > .000001f; n++)
            {
                float time = p.Sweep(pos, delta, PlayerRadius, -1, out float2 normal);
                if (time > 1) return pos + delta;
                pos += delta * math.max(0, time - .01f / math.length(delta));
                delta *= 1 - time;
                delta -= normal * math.dot(delta, normal);
                delta = Limit(pos + delta) - pos;
            }
            return pos;
        }
    }
}
