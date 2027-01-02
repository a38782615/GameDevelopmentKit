using System;
using Unity.Mathematics;
using static ET.Client.IslandCollision;
using static ET.Client.IslandSite;

namespace ET.Client
{
    public static class IslandRooms
    {
        public static bool UnderRoof(this IslandSite site, float2 point)
        {
            int key = Cell(point);
            return key >= 0 && (site.Areas[key] > 0 || site.Blocks[key] != IslandBlock.Empty);
        }

        public static bool Dry(this IslandSite site, int cell)
        {
            if (cell < 0 || cell >= Count) return false;
            float2 point = Center(cell);
            // 对齐生境网格，整格都要在岸内。首尾包含与邻格共用的边。
            int start = TidalSampling.Index(point.x - Half, point.y - Half);
            int steps = Size / TidalWorld.Spacing;
            if (start % TidalWorld.Columns + steps >= TidalWorld.Columns || start / TidalWorld.Columns + steps >= TidalWorld.Rows)
                return false;
            for (int y = 0; y <= steps; y++)
            {
                int offset = start + y * TidalWorld.Columns;
                for (int x = 0; x <= steps; x++)
                    if (site.World.Level[offset + x] < 0) return false;
            }
            return true;
        }

        private static void Visit(this IslandSite site, int cell, bool walking)
        {
            if (site.Regions[cell] != 0) return;
            IslandBlock block = site.Blocks[cell];
            if (block != IslandBlock.Empty && (!walking || block != IslandBlock.OpenDoor)) return;
            site.Regions[cell] = -1;
            site.Queue.Add(cell);
        }

        public static void RebuildRooms(this IslandSite site)
        {
            foreach (int cell in site.Floor) site.Areas[cell] = 0;
            site.Floor.Clear();
            site.Rooms = site.SmallRoom = site.WetRooms = 0;
            site.Scan(false);
            // 无开门时，房间与通行区共用一次扫描。开着的门只连通通行区。
            foreach (int cell in site.Pieces)
            {
                if (site.Blocks[cell] != IslandBlock.OpenDoor) continue;
                site.Scan(true);
                break;
            }
        }

        // 逐片扫描空地，触及建筑包围盒外沿的一律属于室外。
        private static void Scan(this IslandSite site, bool walking)
        {
            Array.Clear(site.Regions, 0, Count);
            if (site.Pieces.Count == 0) return;
            int left = Columns, right = 0, top = Rows, bottom = 0;
            foreach (int cell in site.Pieces)
            {
                int x = cell % Columns, y = cell / Columns;
                left = math.min(left, x);
                right = math.max(right, x);
                top = math.min(top, y);
                bottom = math.max(bottom, y);
            }
            if (right - left < 2 || bottom - top < 2) return;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    int start = y * Columns + x;
                    if (site.Regions[start] != 0) continue;
                    site.Queue.Clear();
                    site.Visit(start, walking);
                    if (site.Queue.Count == 0) continue;
                    bool outside = false;
                    for (int i = 0; i < site.Queue.Count; i++)
                    {
                        int key = site.Queue[i], u = key % Columns, v = key / Columns;
                        if (u > left) site.Visit(key - 1, walking);
                        else outside = true;
                        if (u < right) site.Visit(key + 1, walking);
                        else outside = true;
                        if (v > top) site.Visit(key - Columns, walking);
                        else outside = true;
                        if (v < bottom) site.Visit(key + Columns, walking);
                        else outside = true;
                    }
                    if (outside) continue;
                    foreach (int key in site.Queue) site.Regions[key] = start + 1;
                    if (walking) continue;
                    int area = site.Queue.Count;
                    if (area < MinimumArea)
                    {
                        site.SmallRoom = math.max(site.SmallRoom, area);
                        continue;
                    }
                    bool dry = true;
                    foreach (int key in site.Queue)
                    {
                        if (site.Dry(key)) continue;
                        dry = false;
                        break;
                    }
                    if (!dry)
                    {
                        site.WetRooms++;
                        continue;
                    }
                    site.Rooms++;
                    foreach (int key in site.Queue)
                    {
                        site.Areas[key] = area;
                        site.Floor.Add(key);
                    }
                }
            }
        }

        public static bool Door(this IslandBlock block) => block is IslandBlock.Door or IslandBlock.OpenDoor;

        public static bool SideDoor(this IslandSite site, int key)
        {
            int x = key % Columns, y = key / Columns;
            int horizontal = (x > 0 && site.Blocks[key - 1] != 0 ? 1 : 0) +
                             (x + 1 < Columns && site.Blocks[key + 1] != 0 ? 1 : 0);
            int vertical = (y > 0 && site.Blocks[key - Columns] != 0 ? 1 : 0) +
                           (y + 1 < Rows && site.Blocks[key + Columns] != 0 ? 1 : 0);
            return vertical > horizontal;
        }

        public static int NearestDoor(this IslandSurvivor p)
        {
            int cell = Cell(p.Position), best = -1;
            float distance = Size * Size * 3.25f;
            if (cell < 0 || p.Site.Pieces.Count == 0) return best;
            for (int y = -2; y <= 2; y++)
            {
                for (int x = -2; x <= 2; x++)
                {
                    int key = At(cell % Columns + x, cell / Columns + y);
                    if (key < 0 || !p.Site.Blocks[key].Door()) continue;
                    float d = math.distancesq(p.Position, Center(key));
                    if (d >= distance) continue;
                    distance = d;
                    best = key;
                }
            }
            return best;
        }

        // 手动直走时，朝敞开的门口微调方向。只调整本帧输入，仍由连续碰撞决定实际位移。
        public static float2 AlignDoor(this IslandSurvivor p, int key, float2 delta)
        {
            if (key < 0 || p.Site.Blocks[key] != IslandBlock.OpenDoor) return delta;
            float2 gap = Center(key) - p.Position;
            int along = p.Site.SideDoor(key) ? 0 : 1, across = 1 - along;
            if (gap[along] * delta[along] <= 0 || math.abs(gap[along]) > Size + PlayerRadius ||
                math.abs(gap[across]) >= Half || math.abs(delta[across]) > math.abs(delta[along]) * .25f)
                return delta;
            float length = math.length(delta);
            delta[across] = math.clamp(gap[across], -length * .68f, length * .68f);
            delta[along] = math.sign(delta[along]) * math.sqrt(math.max(0, length * length - delta[across] * delta[across]));
            return delta;
        }

        public static string ToggleDoor(this IslandSurvivor p, int cell)
        {
            IslandSite site = p.Site;
            if (cell < 0 || cell >= Count || !site.Blocks[cell].Door()) return "靠近木门再按 Q";
            bool close = site.Blocks[cell] == IslandBlock.OpenDoor;
            if (close)
            {
                if (p.AtDoor(cell)) return "请先离开门口再关门";
                if (site.Nearby[cell] != null)
                {
                    foreach (int id in site.Nearby[cell])
                        if (!p.Absent(id) && FitsCell(site.Centers[id], site.Radii[id], cell)) return "门口有物件，暂时无法关门";
                }
            }
            site.Blocks[cell] = close ? IslandBlock.Door : IslandBlock.OpenDoor;
            site.Scan(true);
            site.Revision++;
            return null;
        }
    }
}
