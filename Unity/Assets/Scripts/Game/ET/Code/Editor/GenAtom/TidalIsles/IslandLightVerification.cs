using System;
using System.IO;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using static ET.Client.IslandCollision;
using static ET.Client.IslandConstruction;
using static ET.Client.IslandSite;

namespace ET.Client
{
    // 只使用独立的角色和试验场，不会更改当前地图、日历或行囊。
    public static class IslandLightVerification
    {
        private const string Menu = "ET/GenAtom/Tidal Isles/Verify lights";

        [MenuItem(Menu, true)]
        private static bool Ready() => EditorApplication.isPlaying && Tables.Instance?.DTIslandHero?.DataList != null;

        [MenuItem(Menu)]
        public static void Verify()
        {
            const string report = "Temp/TidalIsles-Lights.txt";
            using var log = new StreamWriter(report, false);
            int checks = 0;
            void Check(bool ok, string message)
            {
                if (!ok)
                {
                    log.WriteLine($"FAIL {message}");
                    throw new InvalidOperationException($"[IslandLights] {message}");
                }
                checks++;
            }

            int origin = Cell(new float2(20, 20));
            var world = new TidalWorld();
            Array.Fill(world.Level, (short)100);
            IslandSurvivor Fresh(string id = "yan")
            {
                var player = IslandSurvival.Begin(Tables.Instance.DTIslandHero.Get(id), Center(origin) - 320);
                player.EnterWorld(world);
                return player;
            }
            var plan = new IslandPlan();
            bool Build(IslandSurvivor actor, IslandTool tool, int cell, int rotation = 0)
            {
                actor.Plan(plan, tool, cell, cell, rotation);
                return actor.Construct(plan);
            }

            var p = Fresh();
            var c = p.Climate;
            Check(!p.Survival && c.Daylight() == 1, "初次登岛为明亮白天");
            for (int d = 0; d < c.YearDays; d++)
            {
                c.ReadDate(d * IslandClimate.DaySeconds);
                double night = (d + (double)c.NightStart) * IslandClimate.DaySeconds;
                for (double time = night; time < (d + 1) * IslandClimate.DaySeconds; time += .5)
                {
                    c.ReadDate(time);
                    Check(c.Phase == IslandPhase.Night && c.Daylight() == 0, "整段黑夜无环境光");
                }
                c.ReadDate((d + 1) * IslandClimate.DaySeconds - .01);
                Check(c.Daylight() == 0, "夜末无提前曙光");
                c.ReadDate((d + 1) * IslandClimate.DaySeconds + 10);
                Check(c.Daylight() == 1, "天亮恢复");
            }
            var lamp = IslandSurvival.Gear("lamp");
            var torch = IslandSurvival.Gear("torch");
            var kit = IslandSurvival.Gear(FireId);
            Check(IslandFirelight.HandRange(lamp) > IslandFirelight.HandRange(torch) &&
                IslandFirelight.HandRange(torch) > 0 && IslandFirelight.HandRange(kit) == 0 &&
                IslandFirelight.HandRange(IslandSurvival.Gear("axe")) == 0, "手持发光物");
            log.WriteLine($"PASS 日历和装备 {checks}");

            foreach (var hero in Tables.Instance.DTIslandHero.DataList)
            {
                p = Fresh(hero.Id);
                Check(p.Quantity(FireId) == 1, "初始物资");
                int proposed = p.FindFireSite(plan);
                Check(proposed >= 0 && !p.AtDoor(proposed) &&
                    math.abs(Center(proposed).x - p.Position.x) >= 50, "就近选址避开人物");
                Check(p.Construct(plan) && p.Quantity(FireId) == 0 && p.NearestFire() == proposed, "放置后可触及");
                Check(!p.Construct(plan) && p.Site.Fires.Count == 1, "不可重复提交");
                IslandCampfire fire = p.Site.Fires[proposed];
                Check(fire.Burning && fire.Radius() == IslandCampfire.Range && p.Site.Firelit(p.Position), "自动点火");
                Check(!p.Clear(p.Position, Center(proposed)), "石圈脚底碰撞");
                Check(!Build(p, IslandTool.Wall, proposed) && !Build(p, IslandTool.Door, proposed), "不能覆盖篝火");
                Check(!Build(p, IslandTool.Campfire, origin), "缺少材料不能建造");
                p.Advance(500);
                Check(fire.Fuel == IslandCampfire.InitialFuel, "自由模式燃料冻结");
                int supplies = p.Quantity("twig") + p.Quantity("wood");
                p.Tend(proposed, true);
                Check(supplies == p.Quantity("twig") + p.Quantity("wood"), "自由模式不会误扣添柴材料");
                p.Tend(proposed, false);
                Check(!fire.Burning && !p.Site.Firelit(p.Position), "熄火");
                p.Survival = true;
                p.Advance(8);
                Check(fire.Fuel == IslandCampfire.InitialFuel, "熄灭期间燃料冻结");
                p.Tend(proposed, false);
                p.Advance(8);
                float fuel = fire.Fuel;
                Check(fuel == IslandCampfire.InitialFuel - 8, "生存模式燃料消耗");
                Check(Build(p, IslandTool.Remove, proposed) && p.Site.Fires.Count == 0 && p.Quantity(FireId) == 1 &&
                    p.Clear(p.Position, Center(proposed)), "拆除回收和碰撞释放");
                Check(Build(p, IslandTool.Campfire, proposed) && p.Site.Fires[proposed].Fuel == fuel, "拆装不重置燃料");
            }
            log.WriteLine($"PASS 角色和建造 {checks}");

            p = Fresh();
            Check(!Build(p, IslandTool.Campfire, Cell(p.Position)), "不能放在角色脚下");
            Check(!Build(p, IslandTool.Campfire, -1), "不能越界");
            int level = TidalSampling.Index(20, 20);
            world.Level[level] = -1;
            Check(!Build(p, IslandTool.Campfire, origin), "不能放入水中");
            world.Level[level] = 100;
            p.Plan(plan, IslandTool.Campfire, origin, origin, 0);
            p.Position = Center(origin);
            Check(!p.Construct(plan) && p.Quantity(FireId) == 1, "提交时复核人物位置");
            p.Position += new float2(80, 0);
            Check(Build(p, IslandTool.Campfire, origin), "放置燃料测试篝火");
            VerifyFuel(p, origin, Check);
            log.WriteLine($"PASS 燃料和安全范围 {checks}");
            for (int r = 0; r < 4; r++)
            {
                p = Fresh();
                Check(Build(p, IslandTool.Cottage, origin, r), "建房");
                int door = Offset(origin, 0, 2, r);
                Check(!Build(p, IslandTool.Campfire, door), "木门不能放置篝火");
                Check(Build(p, IslandTool.Campfire, origin), "室内点火");
                Check(p.Site.Rooms == 1 && p.Site.Floor.Count == 12 && p.Site.UnderRoof(Center(origin)), "室内面积和屋顶不变");
                float2 outside = Center(Offset(origin, 0, 3, r));
                float2 wall = Center(Offset(origin, 1, 3, r));
                float2 inside = Center(Offset(origin, 1, 0, r));
                Check(p.Site.Firelit(inside) && !p.Site.Firelit(outside), "关门遮光");
                Check(p.ToggleDoor(door) == null && p.Site.Firelit(outside) && !p.Site.Firelit(wall), "开门透光且两侧墙体遮光");
                Check(p.Site.Floor.Count == 12 && p.Site.Rooms == 1, "开门不破坏房间");
                Check(p.ToggleDoor(door) == null && !p.Site.Firelit(outside), "再次关门阻断光照");
                p.Position = inside;
                p.Survival = true;
                p.Climate.SetPhase(IslandPhase.Night);
                float life = p.Durability["axe"];
                p.Advance(1);
                Check(p.Sanity == p.Hero.Sanity && p.Durability["axe"] == life, "篝火照明保护精神，不磨损斧头");
                p.Position = outside;
                p.Advance(1);
                Check(p.Sanity < p.Hero.Sanity, "隔门不能获得保护");
                Check(Build(p, IslandTool.Remove, origin) && p.Site.Floor.Count == 12 && p.Site.Rooms == 1, "拆除不破坏房间");
            }
            log.WriteLine($"PASS 四向房屋和遮挡 {checks}");
            p = Fresh();
            p.Counts["fiber"] = 2;
            p.Craft(kit);
            Check(p.Quantity(FireId) == 2 && p.Quantity("wood") == 0 && p.Quantity("fiber") == 0, "按配方制作第二座篝火");
            int right = Offset(origin, 4, 0, 0);
            Check(Build(p, IslandTool.Campfire, origin) && Build(p, IslandTool.Campfire, right), "多座篝火");
            int divider = Offset(origin, 2, 0, 0);
            Check(Build(p, IslandTool.Wall, divider), "火堆之间可以砌墙");
            p.Position = Center(Offset(origin, 3, 0, 0));
            Check(p.NearestFire() == right && p.Site.Firelit(p.Position), "两侧光照独立");
            p.Tend(right, false);
            Check(!p.Site.Firelit(p.Position) && p.Site.Fires[origin].Burning, "熄灭一侧不影响另一侧");
            Check(Build(p, IslandTool.Remove, divider) && p.Site.Firelit(p.Position), "拆墙后另一侧的光能到达");
            p.Plan(plan, IslandTool.Remove, origin, right, 0);
            Check(p.Construct(plan) && p.Quantity(FireId) == 2 && p.Site.Fires.Count == 0 &&
                !p.Site.Firelit(p.Position), "拖动回收多座篝火");
            int near = Offset(origin, 1, 0, 0);
            p.Position = Center(near);
            Check(Build(p, IslandTool.Campfire, origin) && Build(p, IslandTool.Wall, near + 1), "碰撞试验布置");
            Check(p.Navigate(Center(Offset(origin, -2, 0, 0))) && p.Site.Route.Points.Count > 1, "寻路可以绕开石圈");
            p.Position = Center(Offset(origin, 3, 0, 0));
            p.Tend(origin, false);
            Check(p.Site.Fires[origin].Burning && !p.Site.Firelit(p.Position), "不能远程关闭篝火");
            world.Items.Add(new TidalItem { X = 20, Y = 20, Size = 1, Kind = TidalKind.Grass });
            p = Fresh();
            Check(Build(p, IslandTool.Campfire, origin) && p.Absent(0) && !p.CanReturn(0), "篝火压住草丛且阻止地下再生");
            Check(Build(p, IslandTool.Remove, origin) && !p.Absent(0), "拆除后恢复草丛");
            log.WriteLine($"PASS 多光源、寻路和再生 {checks}");
            log.WriteLine($"PASS checks={checks}");
            Debug.Log($"[IslandLights] PASS checks={checks} report={report}");
        }

        private static void VerifyFuel(IslandSurvivor p, int cell, Action<bool, string> check)
        {
            var fire = p.Site.Fires[cell];
            var center = Center(cell);
            check(p.Site.Firelit(center + new float2(301, 0)) &&
                !p.Site.Firelit(center + new float2(IslandCampfire.Range, 0)), "照明边界");
            p.Survival = true;
            fire.Fuel = 20;
            check(fire.Radius() < IslandCampfire.Range, "低燃料时光圈收缩");
            p.Advance(22);
            check(!fire.Burning && fire.Fuel == 0 && fire.Radius() == 0, "燃尽");
            p.Tend(cell, false);
            check(fire.Burning && fire.Fuel == 120 && p.Quantity("wood") == 1, "燃尽后用木料重燃");
            p.Tend(cell, true);
            p.Tend(cell, true);
            check(fire.Fuel == 285 && p.Quantity("twig") == 1, "木料用尽后改用枝条");
            p.Position = center + new float2(160, 0);
            p.Tend(cell, true);
            check(p.Quantity("twig") == 1 && fire.Fuel == 285, "远处不能添柴");
            p.Position = center + new float2(80, 0);
            fire.Fuel = IslandCampfire.Capacity;
            p.Tend(cell, true);
            check(p.Quantity("twig") == 1, "满燃料不扣材料");
            fire.Burning = false;
            fire.Fuel = 0;
            p.Counts.Remove("twig");
            p.Tend(cell, false);
            check(!fire.Burning && fire.Fuel == 0, "缺少燃料不能点火");
        }
    }
}
