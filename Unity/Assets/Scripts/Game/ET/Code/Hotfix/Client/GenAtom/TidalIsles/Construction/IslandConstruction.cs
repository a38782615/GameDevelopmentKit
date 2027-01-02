using Unity.Mathematics;
using static ET.Client.IslandCollision;
using static ET.Client.IslandSite;

namespace ET.Client
{
    public static class IslandConstruction
    {
        // 建筑可暂时压住低矮植物和散物，不获得掉落。树木、岩石、动物等必须先绕开或采集。
        private static bool CanCover(TidalKind kind) => kind is TidalKind.Sprout or TidalKind.Bloom or TidalKind.Grass
            or TidalKind.Cap or TidalKind.Berry or TidalKind.Reed or TidalKind.Coconut or TidalKind.Shell
            or TidalKind.Flint or TidalKind.Wood or TidalKind.Star;

        private static string Conflict(IslandSurvivor p, IslandPlan plan, int cell, IslandBlock next)
        {
            IslandSite site = p.Site;
            IslandBlock current = site.Blocks[cell];
            if (plan.Tool == IslandTool.Remove) return null;
            if (site.Fires.ContainsKey(cell)) return "这里已有篝火";
            if (plan.Tool == IslandTool.Campfire && current != IslandBlock.Empty) return "不能在墙上或门口生火";
            if (plan.Tool == IslandTool.Cottage && current != IslandBlock.Empty) return "这里已有建筑";
            if (current == next && next != IslandBlock.Empty) return null;
            if (!site.Dry(cell)) return "请选完整的陆地格";
            if ((next != IslandBlock.Empty || plan.Tool == IslandTool.Campfire) && p.AtDoor(cell)) return "请先让角色离开这一格";
            var nearby = site.Nearby[cell];
            if (nearby == null) return null;
            foreach (int i in nearby)
            {
                if (p.Absent(i) || !FitsCell(site.Centers[i], site.Radii[i], cell)) continue;
                if (!CanCover(site.World.Items[i].Kind)) return "请绕开树木、岩石和动物";
                plan.Cover.Add(i);
            }
            return null;
        }

        private static void Mark(IslandSurvivor p, IslandPlan plan, int key, IslandBlock next)
        {
            if (key < 0)
            {
                plan.Error = "不能超出地图";
                return;
            }
            plan.Cells.Add(key);
            plan.Blocks.Add(next);
            string reason = Conflict(p, plan, key, next);
            if (reason != null)
            {
                plan.Error ??= reason;
                plan.Invalid.Add(key);
                return;
            }
            if (plan.Tool == IslandTool.Campfire) plan.Fires++;
            if (plan.Tool == IslandTool.Remove && p.Site.Fires.ContainsKey(key)) plan.Fires--;
            IslandBlock current = p.Site.Blocks[key];
            if (current == next || current.Door() && next.Door()) return;
            if (current == IslandBlock.Brick) plan.Bricks--;
            if (current.Door()) plan.Doors--;
            if (next == IslandBlock.Brick) plan.Bricks++;
            if (next.Door()) plan.Doors++;
        }

        public static int Offset(int key, int u, int v, int rotation)
        {
            int x = key % Columns, y = key / Columns;
            return (rotation & 3) switch
            {
                1 => At(x - v, y + u),
                2 => At(x - u, y - v),
                3 => At(x + v, y - u),
                _ => At(x + u, y + v)
            };
        }

        public static void Plan(this IslandSurvivor p, IslandPlan plan, IslandTool tool, int anchor, int end, int rotation)
        {
            plan.Cells.Clear();
            plan.Blocks.Clear();
            plan.Invalid.Clear();
            plan.Cover.Clear();
            plan.Error = null;
            plan.Anchor = anchor;
            plan.End = end;
            plan.Tool = tool;
            plan.Rotation = rotation;
            plan.Bricks = plan.Doors = plan.Fires = 0;
            if (anchor < 0 || anchor >= Count || end < 0 || end >= Count)
            {
                plan.Error = "请选择地图内的地格";
                return;
            }

            if (tool == IslandTool.Cottage)
            {
                // 预设净空 4 × 3，外圈 6 × 5。一处木门随整座房屋旋转。
                for (int y = -2; y <= 2; y++)
                {
                    for (int x = -2; x <= 3; x++)
                    {
                        bool wall = x == -2 || x == 3 || math.abs(y) == 2;
                        var next = !wall ? IslandBlock.Empty : x == 0 && y == 2 ? IslandBlock.Door : IslandBlock.Brick;
                        Mark(p, plan, Offset(end, x, y, rotation), next);
                    }
                }
            }
            else if (tool == IslandTool.Door) Mark(p, plan, end, IslandBlock.Door);
            else if (tool == IslandTool.Campfire) Mark(p, plan, end, IslandBlock.Empty);
            else
            {
                int dx = end % Columns - anchor % Columns;
                int dy = end / Columns - anchor / Columns;
                if (math.abs(dx) >= math.abs(dy)) dy = 0;
                else dx = 0;
                int count = math.abs(dx) + math.abs(dy);
                int step = (int)math.sign(dx) + (int)math.sign(dy) * Columns;
                for (int i = 0; i <= count; i++)
                    Mark(p, plan, anchor + i * step, tool == IslandTool.Remove ? IslandBlock.Empty : IslandBlock.Brick);
            }
            if (plan.Error != null) return;
            if (plan.Bricks == 0 && plan.Doors == 0 && plan.Fires == 0)
                plan.Error = tool == IslandTool.Remove ? "选择要拆除的墙、门或篝火" : "这格已经放好了";
            else if (plan.Bricks > p.Quantity(BrickId)) plan.Error = "砖块不足，用石块制作";
            else if (plan.Doors > p.Quantity(DoorId)) plan.Error = "木门不足，用木料制作";
            else if (plan.Fires > p.Quantity(FireId)) plan.Error = "缺少篝火，按 B 在行囊中制作";
        }

        public static int FindFireSite(this IslandSurvivor p, IslandPlan plan)
        {
            int here = Cell(p.Position), best = -1;
            float score = float.MaxValue;
            // 快捷放置必须伸手可及。以人物侧方为先，避开低矮植物和角色遮挡。
            for (int y = -2; y <= 2; y++)
            {
                for (int x = -2; x <= 2; x++)
                {
                    int cell = Offset(here, x, y, 0);
                    if (cell < 0 || !p.Site.Reaches(p.Position, Center(cell), IslandCampfire.Reach)) continue;
                    p.Plan(plan, IslandTool.Campfire, cell, cell, 0);
                    if (plan.Invalid.Count > 0) continue;
                    float2 delta = Center(cell) - p.Position;
                    // 前后方向的火容易被纸偶挡住，两侧都没位置时再选它们。
                    float weight = math.abs(math.length(delta) - 66) + math.abs(delta.y) * .65f +
                        plan.Cover.Count * 14 + (delta.x * p.Facing < 0 ? 6 : 0) + (math.abs(delta.x) < 50 ? 130 : 0);
                    if (weight >= score) continue;
                    score = weight;
                    best = cell;
                }
            }
            p.Plan(plan, IslandTool.Campfire, best, best, 0);
            if (best < 0) plan.Error = "附近没有干燥空地，请移动或按 J 选址";
            return best;
        }

        public static int FindPlot(this IslandSurvivor p, IslandPlan plan, int around, int rotation)
        {
            // 从镜头所在的地格逐圈查找，优先保留原有植被并给门外留一格通道。
            int best = -1;
            float score = float.MaxValue;
            if (around < 0) around = Cell(p.Position);
            for (int ring = 0; ring <= 36 && ring <= score; ring++)
            {
                for (int y = -ring; y <= ring; y++)
                {
                    for (int x = -ring; x <= ring; x++)
                    {
                        if (math.max(math.abs(x), math.abs(y)) != ring) continue;
                        int key = Offset(around, x, y, 0);
                        if (key < 0 || !p.Site.Dry(key)) continue;
                        int approach = Offset(key, 0, 3, rotation);
                        if (approach < 0 || !p.Site.Dry(approach)) continue;
                        float2 at = Center(approach), gate = Center(Offset(key, 0, 2, rotation));
                        // 门外格中心可能是空的，但门槛仍可能被石子卡住。检查整段入口。
                        if (!p.Clear(at, gate)) continue;
                        bool ok = true;
                        plan.Tool = IslandTool.Cottage;
                        plan.Cover.Clear();
                        for (int v = -2; ok && v <= 2; v++)
                        {
                            for (int u = -2; u <= 3; u++)
                            {
                                int n = Offset(key, u, v, rotation);
                                // 自动选址给角色多留半个寻路步长，不把人挤在墙角。
                                if (n >= 0 && math.cmax(math.abs(p.Position - Center(n))) >= Half + PlayerRadius + Size / 8 &&
                                    Conflict(p, plan, n, IslandBlock.Brick) == null) continue;
                                ok = false;
                                break;
                            }
                        }
                        if (!ok) continue;
                        float weight = math.sqrt(x * x + y * y) + plan.Cover.Count * .55f;
                        if (weight >= score) continue;
                        best = key;
                        score = weight;
                    }
                }
            }
            p.Plan(plan, IslandTool.Cottage, best, best, rotation);
            return best;
        }

        private static void Cover(this IslandSurvivor p, int cell)
        {
            var site = p.Site;
            var nearby = site.Nearby[cell];
            if (nearby == null) return;
            foreach (int id in nearby)
            {
                if (p.Absent(id) || !CanCover(site.World.Items[id].Kind) || !FitsCell(site.Centers[id], site.Radii[id], cell)) continue;
                site.Covered[id] = true;
                site.Waiting.Add(id);
            }
        }

        private static void Pay(this IslandSurvivor p, string id, int count)
        {
            if (count > 0) p.Take(id, count);
            else if (count < 0) p.Add(IslandSurvival.Gear(id), -count);
        }

        public static bool Construct(this IslandSurvivor p, IslandPlan plan)
        {
            // 在提交的同一帧复核整张图纸，防止预览后变动的库存、人物或动物造成部分扣料。
            p.Plan(plan, plan.Tool, plan.Anchor, plan.End, plan.Rotation);
            if (plan.Error != null || p.Health <= 0) return false;
            p.Pay(BrickId, plan.Bricks);
            p.Pay(DoorId, plan.Doors);
            p.Pay(FireId, plan.Fires);
            var site = p.Site;
            for (int i = 0; i < plan.Cells.Count; i++)
            {
                int key = plan.Cells[i];
                if (plan.Tool == IslandTool.Campfire)
                {
                    float fuel = site.RecoveredFuel.Count > 0 ? site.RecoveredFuel.Pop() : IslandCampfire.InitialFuel;
                    site.Fires.Add(key, new IslandCampfire { Fuel = fuel, Burning = fuel > 0 });
                    p.Cover(key);
                    continue;
                }
                if (plan.Tool == IslandTool.Remove && site.Fires.TryGetValue(key, out var fire))
                {
                    // 回收保留余量，反复拆装不能刷满燃料。
                    site.RecoveredFuel.Push(fire.Fuel);
                    site.Fires.Remove(key);
                    continue;
                }
                IslandBlock old = site.Blocks[key], next = plan.Blocks[i];
                if (old == next || old.Door() && next.Door()) continue;
                if (old == IslandBlock.Empty) site.Pieces.Add(key);
                if (next == IslandBlock.Empty) site.Pieces.Remove(key);
                site.Blocks[key] = next;
                if (next != IslandBlock.Empty) p.Cover(key);
            }
            if (plan.Bricks != 0 || plan.Doors != 0)
            {
                site.Pieces.Sort();
                site.RebuildRooms();
                foreach (int cell in site.Floor) p.Cover(cell);
            }
            p.RestoreGround();
            site.Revision++;
            return true;
        }
    }
}
