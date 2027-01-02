using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using static ET.Client.IslandCollision;
using static ET.Client.IslandSite;

namespace ET.Client
{
    // 所有试验在独立的地图快照与背包上执行，不改正在玩的这一局。
    public static class IslandShelterVerification
    {
        private const string Menu = "ET/GenAtom/Tidal Isles/Verify shelter";
        private const string SitesMenu = "ET/GenAtom/Tidal Isles/Verify building sites";
        private static bool running;

        [MenuItem(Menu, true)]
        private static bool Ready() => EditorApplication.isPlaying && Tables.Instance?.DTIslandHero?.DataList != null;

        [MenuItem(SitesMenu, true)]
        private static bool CanRun() => !running && Ready();

        [MenuItem(SitesMenu)]
        public static void CheckSites() => CheckSitesAsync().Forget();

        private static async UniTask CheckSitesAsync()
        {
            const string file = "Temp/TidalIsles-Sites.txt";
            running = true;
            try
            {
                File.WriteAllText(file, "Running\n");
                TidalConfig config = TidalWorldGenerator.Parse(File.ReadAllText("Assets/Res/Texture/TidalIsles/Atlas.json"));
                var cases = (JArray)JObject.Parse(File.ReadAllText("../Tools/TidalIsles/unity-reference.json"))["Cases"];
                const int rotations = 4;
                int passes = 0, total = rotations * cases.Count;
                foreach (JObject sample in cases)
                {
                    int seed = sample.Value<int>("Seed");
                    var token = Application.exitCancellationToken;
                    var world = await UniTask.RunOnThreadPool(() => TidalWorldGenerator.Generate(config, seed, token),
                        cancellationToken: token);
                    if (!Ready()) return;
                    for (int rotation = 0; rotation < rotations; rotation++)
                    {
                        var p = IslandSurvival.Begin(Tables.Instance.DTIslandHero.Get("lin"), (float2)world.Home);
                        p.EnterWorld(world);
                        var plan = new IslandPlan();
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        int key = p.FindPlot(plan, Cell((float2)world.Home), rotation);
                        double plotMs = watch.Elapsed.TotalMilliseconds;
                        bool placed = key >= 0 && p.Construct(plan) && p.Site.Floor.Count == 12;
                        bool closed = placed && !p.Navigate(Center(key)) && p.Site.Route.Nodes.Count == 0;
                        int door = IslandConstruction.Offset(key, 0, 2, rotation);
                        watch.Restart();
                        bool opened = closed && p.ToggleDoor(door) == null && p.Navigate(Center(key));
                        double pathMs = watch.Elapsed.TotalMilliseconds;
                        bool Traverse()
                        {
                            foreach (float2 step in p.Site.Route.Points)
                            {
                                if (!p.Clear(p.Position, step)) return false;
                                p.Position = step;
                            }
                            return math.distancesq(p.Position, p.Destination) < .01f;
                        }
                        float2 start = p.Position;
                        bool entered = opened && Traverse() && p.Site.Areas[Cell(p.Position)] == 12;
                        bool returned = entered && p.Navigate(start) && Traverse();
                        File.AppendAllText(file, $"seed={seed} turn={rotation} key={key} placed={placed} closed={closed} open={opened} entered={entered} roundTrip={returned} " +
                            $"plot={plotMs:F2}ms path={pathMs:F2}ms nodes={p.Site.Route.Nodes.Count} error={plan.Error}\n");
                        if (returned) passes++;
                    }
                }
                if (passes != total || passes == 0) throw new InvalidDataException($"检查通过 {passes}/{total}，详见 {file}");
                File.AppendAllText(file, $"PASS {passes}/{total}\n");
                Debug.Log($"[IslandShelter] PASS sites={passes}/{total}");
            }
            catch (OperationCanceledException)
            {
                File.AppendAllText(file, "Cancelled\n");
            }
            catch (Exception ex)
            {
                File.AppendAllText(file, $"FAIL {ex}\n");
                Debug.LogException(ex);
            }
            finally
            {
                running = false;
            }
        }

        [MenuItem(Menu)]
        public static void Verify()
        {
            int checks = 0;
            void Check(bool ok, string name)
            {
                if (!ok) throw new InvalidOperationException($"[IslandShelter] 失败 {name}");
                checks++;
            }

            var hero = Tables.Instance.DTIslandHero.Get("lin");
            var world = new TidalWorld();
            Array.Fill(world.Level, (short)100);
            var plan = new IslandPlan();
            int CellAt(int x, int y) => At(x + Columns / 2, y + Rows / 2);
            IslandSurvivor Fresh()
            {
                var player = IslandSurvival.Begin(hero, Center(CellAt(-8, -8)));
                player.EnterWorld(world);
                return player;
            }
            var p = Fresh();
            void Line(int x, int y, int u, int v, IslandTool tool = IslandTool.Wall)
            {
                p.Plan(plan, tool, CellAt(x, y), CellAt(u, v), 0);
                Check(p.Construct(plan), $"{tool} ({x},{y}) 到 ({u},{v}) {plan.Error}");
            }
            void Room(int width, int height)
            {
                Line(0, 0, width + 1, 0);
                Line(0, 1, 0, height);
                Line(width + 1, 1, width + 1, height);
                Line(0, height + 1, width + 1, height + 1);
            }

            Check(!p.Survival, "默认关闭生存判定");
            p.Advance(IslandSurvival.Day * 15 + IslandSurvival.Night);
            Check(p.Health == hero.Health && p.Hunger == hero.Hunger && p.Sanity == hero.Sanity &&
                  p.Age > IslandSurvival.Day * 15, "自由模式下昼夜和年龄照常推进");
            p.Counts["meat"] = 1;
            p.Use(IslandSurvival.Gear("meat"));
            Check(p.Health == hero.Health && p.Sanity == hero.Sanity && p.Quantity("meat") == 0, "自由模式生食无伤害");
            p.Counts["spear"] = 1;
            p.Durability["spear"] = 12;
            p.Worn.Hand = "spear";
            p.Harvested.Clear();
            p.Site = null;
            p.Harvest(0, IslandSurvival.Rule(TidalKind.Crab));
            Check(p.Health == hero.Health && p.Durability["spear"] == 11, "自由模式无采集伤害，工具仍磨损");
            p.Survival = true;
            p.Hunger = p.Sanity = 0;
            p.Advance(1);
            Check(p.Health < hero.Health, "恢复判定后饥饿和精神耗尽扣血");

            p = Fresh();
            Room(3, 3);
            Check(p.Site.Floor.Count == 0 && p.Site.SmallRoom == 9 && p.Site.Rooms == 0, "9 格不产生阴影");
            p = Fresh();
            Room(5, 2);
            Check(p.Site.Floor.Count == 10 && p.Site.Rooms == 1 && p.Site.Areas[CellAt(1, 1)] == 10, "10 格净空成房");
            int door = CellAt(3, 3);
            int before = p.Quantity(BrickId);
            Line(3, 3, 3, 3, IslandTool.Door);
            Check(p.Quantity(BrickId) == before + 1 && p.Quantity(DoorId) == 1, "换门回收原砖");
            Check(p.Site.Floor.Count == 10 && p.Site.Areas[door] == 0, "门框不计入室内");
            float2 inside = Center(CellAt(3, 2)), outside = Center(CellAt(3, 4));
            p.Position = outside;
            Check(!p.Clear(outside, inside) && !p.Navigate(inside), "门关闭阻断直线与寻路");
            Check(p.Site.Route.Nodes.Count == 0, "密闭房间不扩展室外寻路节点");
            Check(p.Slide(inside - outside).y > Center(door).y + Half, "一步跨墙也不能穿门");
            Check(p.ToggleDoor(door) == null && p.Clear(outside, inside) && p.Navigate(inside), "开门后可走进");
            Check(p.Site.Rooms == 1 && p.Site.Floor.Count == 10, "开门不丢阴影");
            p.Position = Center(door);
            Check(p.ToggleDoor(door) != null && p.Site.Blocks[door] == IslandBlock.OpenDoor, "门口有人禁止关门");
            p.Position = inside;
            Check(p.ToggleDoor(door) == null && !p.Clear(inside, outside), "屋内可以关门");
            Line(3, 3, 3, 3, IslandTool.Remove);
            Check(p.Site.Floor.Count == 0 && p.Site.Areas[CellAt(3, 2)] == 0 && p.Quantity(DoorId) == 2, "拆门敞开并返还材料");
            Line(3, 3, 3, 3);
            Check(p.Site.Floor.Count == 10, "补墙恢复房间");
            Line(0, 1, 0, 1, IslandTool.Door);
            Check(p.Site.SideDoor(CellAt(0, 1)), "侧门朝向");
            Check(p.ToggleDoor(CellAt(0, 1)) == null && p.Navigate(Center(CellAt(-2, 2))) && p.Site.Route.Points.Count > 1,
                "可绕行到侧门");
            float2 last = p.Position;
            foreach (float2 next in p.Site.Route.Points)
            {
                Check(p.Clear(last, next), "每段路径都能通过");
                last = next;
            }
            Line(0, 1, 0, 1);
            Line(0, 2, 0, 2, IslandTool.Remove);
            Check(p.Site.Rooms == 0, "拆一格墙立即撤销阴影");
            p = Fresh();
            p.Counts[BrickId] = 100;
            Room(9, 3);
            Line(5, 1, 5, 3);
            Check(p.Site.Rooms == 2 && p.Site.Floor.Count == 24, "共享隔墙的两个房间");
            Line(5, 2, 5, 2, IslandTool.Remove);
            Check(p.Site.Rooms == 1 && p.Site.Floor.Count == 25, "拆除内墙合并为异形房间");
            Line(5, 2, 5, 2, IslandTool.Door);
            Check(p.Site.Rooms == 2 && p.Site.Floor.Count == 24, "共用门框分隔两间");
            p.Position = Center(CellAt(2, 2));
            Check(!p.Navigate(Center(CellAt(7, 2))) && p.Site.Route.Nodes.Count == 0, "面积相同的相邻房间仍独立");
            Check(p.ToggleDoor(CellAt(5, 2)) == null && p.Navigate(Center(CellAt(7, 2))) && p.Site.Rooms == 2,
                "共用门开启后室内通行，遮阴仍分两间");
            Line(1, 0, 1, 0, IslandTool.Remove);
            Check(p.Site.Rooms == 1 && p.Site.Areas[CellAt(1, 1)] == 0 && p.Site.Areas[CellAt(6, 1)] == 12,
                "外墙开口只影响相应房间");

            int plot = CellAt(0, 0);
            for (int turn = 0; turn < 4; turn++)
            {
                p = Fresh();
                p.Plan(plan, IslandTool.Cottage, plot, plot, turn);
                Check(plan.Bricks == 17 && plan.Doors == 1 && plan.Error == null && p.Construct(plan), $"预设砖房方向 {turn}");
                int gate = IslandConstruction.Offset(plot, 0, 2, turn);
                int approach = IslandConstruction.Offset(plot, 0, 3, turn);
                Check(p.Site.Rooms == 1 && p.Site.Floor.Count == 12 && p.Site.Blocks[gate] == IslandBlock.Door &&
                      p.Quantity(BrickId) == 19 && p.Quantity(DoorId) == 1, "旋转不改变消耗或室内面积");
                Check(p.ToggleDoor(gate) == null && p.Clear(Center(approach), Center(plot)), "旋转后门与道路一致");
                float2 forward = math.normalize(Center(gate) - Center(approach));
                p.Position = Center(approach) + new float2(-forward.y, forward.x) * 16;
                bool safe = true;
                for (int i = 0; i < 48; i++)
                {
                    float2 step = p.AlignDoor(p.NearestDoor(), forward * 2);
                    float2 lastPosition = p.Position;
                    p.Position = p.Slide(step);
                    safe &= math.distancesq(lastPosition, p.Position) <= 4.001f && p.Clear(lastPosition, p.Position);
                }
                Check(safe && p.Site.Areas[Cell(p.Position)] == 12, $"直走通过木门且不加速或穿墙，方向 {turn}");
                Check(!p.Construct(plan) && p.Quantity(BrickId) == 19 && p.Quantity(DoorId) == 1, "重复建造不会二次扣料");
            }
            p = Fresh();
            p.Position = Center(plot);
            p.Plan(plan, IslandTool.Wall, plot, plot, 0);
            Check(!p.Construct(plan) && p.Site.Pieces.Count == 0 && p.Quantity(BrickId) == 36, "不能压住人物");
            p.Plan(plan, IslandTool.Wall, CellAt(0, 1), CellAt(39, 1), 0);
            Check(!p.Construct(plan) && p.Site.Pieces.Count == 0 && p.Quantity(BrickId) == 36, "材料不足整行拒绝");
            p.Plan(plan, IslandTool.Cottage, 0, 0, 0);
            Check(!p.Construct(plan) && p.Site.Pieces.Count == 0, "边界不换行");
            world.Level[TidalSampling.Index(5, 45)] = -1;
            p.Plan(plan, IslandTool.Wall, CellAt(0, 1), CellAt(2, 1), 0);
            Check(!p.Construct(plan) && p.Site.Pieces.Count == 0 && p.Quantity(BrickId) == 36, "水域阻断整行落砖");
            world.Level[TidalSampling.Index(5, 45)] = 100;
            Line(1, -2, 1, 2);
            float2 slide = p.Slide(new float2(90, 34));
            Check(slide.x < Size - PlayerRadius && slide.y > p.Position.y + 30, "沿直墙滑动");
            Check(!p.Clear(p.Position, new float2(140, 20)) && p.Navigate(new float2(140, 20)), "长墙自动绕行");
            Check(p.Site.Route.Points.Count > 1, "绕行经过拐点");
            Check(!p.Clear(new float2(10, -100), new float2(55, -80)), "斜线不能切入墙角");

            // 角色夹在墙与矮物之间，最近的 3×3 寻路节点全被挡住，两侧仍有连续的通路。
            world.Items.Add(new TidalItem { X = 20, Y = 30, Size = 1, Kind = TidalKind.Grass });
            p = Fresh();
            Line(-2, -1, 5, -1);
            float2 gap = new float2(20, 11.5f), exit = new float2(100, 70);
            p.Position = gap;
            Check(!p.Clear(gap, exit) && p.Navigate(exit) && p.Site.Route.Points.Count > 1, "狭缝内可以起步绕行");
            p.Position = exit;
            Check(p.Navigate(gap) && p.Site.Route.Points.Count > 1, "可以沿通路返回狭缝");
            p = Fresh();
            Line(-1, -1, 3, -1);
            Line(-1, 0, -1, 4);
            Line(3, 0, 3, 4);
            Line(-1, 5, 3, 5);
            Check(p.Site.Floor.Count == 15 && p.Absent(0), "室内阴影覆盖地表小物");
            p.Position = p.Site.Centers[0];
            Line(3, 2, 3, 2, IslandTool.Remove);
            Check(p.Site.Floor.Count == 0 && p.Absent(0), "阴影移除时不把植物刷在脚下");
            p.Position = exit;
            Check(p.Renew() && !p.Absent(0), "人物离开后恢复小物");
            world.Items.Clear();
            world.Items.Add(new TidalItem { X = 20, Y = 20, Size = 1, Kind = TidalKind.Grass });
            world.Items.Add(new TidalItem { X = 180, Y = 20, Size = 1, Kind = TidalKind.Palm });
            p = Fresh();
            Line(0, 0, 0, 0);
            Check(p.Absent(0) && p.Quantity("fiber") == 2, "压草不发放材料");
            Line(0, 0, 0, 0, IslandTool.Remove);
            Check(!p.Absent(0), "拆除恢复原植被");
            p.Plan(plan, IslandTool.Wall, CellAt(3, 0), CellAt(5, 0), 0);
            Check(!p.Construct(plan) && p.Site.Pieces.Count == 0, "树木禁止落砖");
            p.Position = new float2(100, 20);
            Check(!p.Clear(p.Position, new float2(250, 20)) && p.Slide(new float2(140, 0)).x < 160, "树干阻挡人物");
            Check(p.Navigate(p.Site.Centers[1], 1), "可接近树木采集");
            Check(p.CanGatherAt(p.Site.Route.Points[0], 1), "采集点位于碰撞体外");
            p.Harvested[1] = 1;
            p.Position = p.Site.Centers[1];
            p.Age = 3;
            Check(!p.Renew() && p.Absent(1), "再生不能压人");
            p.Position = new float2(100, 20);
            Line(4, 0, 4, 0);
            Check(!p.Renew() && p.Absent(1), "再生不能覆盖墙体");
            Line(4, 0, 4, 0, IslandTool.Remove);
            Check(p.Renew() && !p.Absent(1), "障碍移走后资源再生");
            world.Items.Clear();
            foreach (TidalKind kind in Enum.GetValues(typeof(TidalKind)))
                world.Items.Add(new TidalItem { X = -1800 + world.Items.Count * 120, Y = 20, Size = 1, Kind = kind });
            p = Fresh();
            for (int i = 0; i < world.Items.Count; i++)
            {
                float2 at = p.Site.Centers[i];
                Check(!p.Clear(at - new float2(50, 0), at + new float2(50, 0)), $"脚底碰撞 {world.Items[i].Kind}");
                Check(p.Clear(at - new float2(50, 39), at + new float2(50, -39)), $"可从背后走过 {world.Items[i].Kind}");
            }
            Debug.Log($"[IslandShelter] PASS checks={checks} kinds={world.Items.Count} areas=9/10/12/24/25 rotations=4");
        }
    }
}
