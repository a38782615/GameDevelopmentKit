using System;
using System.IO;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using static ET.Client.IslandClimate;

namespace ET.Client
{
    // 验证使用独立的日历、人物和地图，不改变正在运行的本局。
    public static class IslandClimateVerification
    {
        private const string Menu = "ET/GenAtom/Tidal Isles/Verify climate";
        private const string Report = "Temp/TidalIsles-Climate.txt";

        [MenuItem(Menu, true)]
        private static bool Ready() => EditorApplication.isPlaying && Tables.Instance?.DTIslandSeason?.DataList != null;

        [MenuItem(Menu)]
        public static void Verify()
        {
            int checks = 0;
            using var log = new StreamWriter(Report, false, new System.Text.UTF8Encoding(false));
            void Check(bool ok, string name)
            {
                if (!ok)
                {
                    log.WriteLine($"FAIL {name}");
                    log.Flush();
                    throw new InvalidOperationException($"[IslandClimate] {name}");
                }
                checks++;
            }
            void Section(string name) { log.WriteLine($"PASS {name} checks={checks}"); log.Flush(); }
            var c = IslandWeather.Begin(731952);
            Check(c.YearDays == 70 && c.Day == 1 && c.Year == 1 && c.Season.Id == "autumn" && c.SeasonDay == 1, "初始日期与70天一年");
            Check(c.Speed == 1 && c.Mode == IslandSky.Auto && c.Intensity == 0 && c.Snow == 0, "自然天气默认值");
            int day = 0;
            for (int i = 0; i < Seasons; i++)
            {
                c.ReadDate(day * (double)DaySeconds);
                Check(c.SeasonIndex == i && c.SeasonDay == 1 && c.Day == day + 1, $"季首 {i}");
                c.ReadDate((day + c.Cycle[i].Days) * (double)DaySeconds - .01);
                Check(c.SeasonIndex == i && c.SeasonDay == c.Cycle[i].Days, $"季末 {i}");
                for (int n = 0; n < c.Cycle[i].Days; n++)
                {
                    c.ReadDate((day + n) * (double)DaySeconds);
                    Check(c.DuskStart > 0 && c.NightStart < 1 && c.DuskStart < c.NightStart && c.Phase == IslandPhase.Day,
                        $"每日三时段均非空 {i}/{n}");
                    double start = (day + n) * (double)DaySeconds;
                    c.ReadDate(start + c.DuskStart * DaySeconds + .001);
                    Check(c.Phase == IslandPhase.Dusk, "白昼黄昏边界");
                    c.ReadDate(start + c.NightStart * DaySeconds + .001);
                    Check(c.Phase == IslandPhase.Night, "黄昏黑夜边界");
                }
                day += c.Cycle[i].Days;
            }
            c.ReadDate(70d * DaySeconds);
            Check(c.Year == 2 && c.Day == 71 && c.SeasonIndex == 0 && c.SeasonDay == 1 && c.ClockText() == "06:00", "跨年与黎明");
            c.ReadDate(700d * DaySeconds);
            Check(c.Year == 11 && c.Day == 701 && c.SeasonIndex == 0, "长周期日历");
            Section("日历与昼夜");

            for (int i = 0; i < Seasons; i++)
            {
                c.SetSeason(i);
                Check(c.SeasonIndex == i && c.Phase == IslandPhase.Day, "季中预览");
                Check((int)math.round(c.DuskStart * Segments) == c.Cycle[i].DaySegments, "季中白昼配置");
                Check((int)math.round((c.NightStart - c.DuskStart) * Segments) == c.Cycle[i].DuskSegments, "季中黄昏配置");
                for (int phaseIndex = 0; phaseIndex < 3; phaseIndex++)
                {
                    c.SetPhase((IslandPhase)phaseIndex);
                    Check((int)c.Phase == phaseIndex, "预览三种时段");
                }
                int before = c.Day;
                c.NextDay();
                Check(c.Day == before + 1 && c.DayProgress == 0 && c.Phase == IslandPhase.Day, "下一天重置黎明");
            }
            Section("面板预览");

            var a = IslandWeather.Begin(13);
            var b = IslandWeather.Begin(13);
            a.Tick(4000);
            for (int i = 0; i < 16000; i++) b.Tick(.25f);
            Check(a.Seconds == b.Seconds && a.Random == b.Random && a.Showers == b.Showers &&
                math.abs(a.Moisture - b.Moisture) < 1e-6f && math.abs(a.Snow - b.Snow) < 1e-6f &&
                math.abs(a.Temperature - b.Temperature) < 1e-5f, "大步长与四分之一秒天气一致");
            var different = IslandWeather.Begin(14);
            different.Tick(4000);
            Check(a.Random != different.Random, "不同种子使用不同天气序列");
            double prior = a.Seconds;
            a.Tick(-1); a.Tick(float.NaN); a.Tick(0);
            Check(a.Seconds == prior, "拒绝负时间及非数值");
            Section("随机与积分");

            c = IslandWeather.Begin(731952);
            int[] wet = new int[4], events = new int[4];
            int snowSeconds = 0, rainSeconds = 0;
            for (int second = 0; second < 2 * c.YearDays * DaySeconds; second++)
            {
                int count = c.Showers;
                c.Tick(1);
                Check(c.Snow >= 0 && c.Snow <= 1 && c.Wetness >= 0 && c.Wetness <= 1 &&
                    c.Intensity >= 0 && c.Intensity <= 1 && math.isfinite(c.Temperature), "天气范围");
                if (c.Intensity > .01f)
                {
                    wet[c.SeasonIndex]++;
                    if (c.Snowing) snowSeconds++; else rainSeconds++;
                }
                if (count != c.Showers) events[c.SeasonIndex]++;
            }
            Check(c.Year == 3 && c.Day == 141, "两个完整年循环");
            Check(wet[2] > wet[0] && wet[2] > wet[3], "春季自然降水多于秋夏");
            Check(snowSeconds > 0 && rainSeconds > 0, "自然过程产生雨和雪");
            Check(Array.TrueForAll(events, n => n > 0), "四季都有自然降水事件");
            log.WriteLine($"seasonWetSeconds={string.Join("/", wet)} showers={string.Join("/", events)} rain={rainSeconds}s snow={snowSeconds}s");
            Section("两年自然演算");

            c = IslandWeather.Begin(4);
            c.SetSeason(1);
            c.SetSky(IslandSky.Snow);
            c.Tick(120);
            Check(c.Snow > .25f && c.Snowing && c.Intensity > .7f && c.Temperature < 0, "冬雪累积");
            float snow = c.Snow;
            c.SetSky(IslandSky.Clear);
            c.Tick(30);
            Check(c.Snow == snow && c.Intensity == 0, "零下晴天积雪保持");
            c.SetSeason(2);
            c.Tick(60);
            Check(c.Snow < snow && !c.Snowing, "春暖融雪");
            c.SetSky(IslandSky.Rain);
            c.Tick(90);
            Check(!c.Snowing && c.Wetness > .1f && c.Snow == 0, "春雨与湿润");
            c.SetSky(IslandSky.Clear);
            c.Tick(600);
            Check(c.Wetness == 0 && c.Intensity == 0 && c.Clouds < .75f, "晴天蒸发");
            c.SetSky(IslandSky.Auto);
            Check(c.Mode == IslandSky.Auto, "返回自然天气");
            Section("雨雪与地表");

            var hero = Tables.Instance.DTIslandHero.Get("lin");
            var world = new TidalWorld();
            Array.Fill(world.Level, (short)100);
            var p = IslandSurvival.Begin(hero, new float2(-180, -180));
            p.EnterWorld(world);
            p.Climate.SetSeason(1);
            p.Climate.SetSky(IslandSky.Snow);
            p.Advance(120);
            Check(!p.Survival && p.Health == hero.Health && p.Hunger == hero.Hunger && p.Sanity == hero.Sanity &&
                p.Climate.Seconds > 120 && p.Climate.Snow > 0, "关闭生存仍推进时间天气");
            float age = p.Age;
            p.Climate.SetSeason(3);
            p.Climate.NextDay();
            Check(p.Age == age && p.Quantity(IslandSite.BrickId) == 36, "预览不消耗角色寿命与物资");
            var plan = new IslandPlan();
            int center = IslandCollision.Cell(new float2(220, 220));
            p.Plan(plan, IslandTool.Cottage, center, center, 0);
            Check(p.Construct(plan), "气候下建造12格房间");
            foreach (int floor in p.Site.Floor)
                Check(p.Site.UnderRoof(IslandCollision.Center(floor)), "有效室内遮雨");
            int door = IslandConstruction.Offset(center, 0, 2, 0);
            Check(p.ToggleDoor(door) == null && p.Site.UnderRoof(IslandCollision.Center(center)), "开门保持室内遮雨");
            p.Plan(plan, IslandTool.Remove, door, door, 0);
            Check(p.Construct(plan) && !p.Site.UnderRoof(IslandCollision.Center(center)), "拆门后室内暴露天气");
            p.Survival = true;
            p.Climate.SetSeason(1);
            p.Climate.SetSky(IslandSky.Clear);
            p.Climate.SetPhase(IslandPhase.Night);
            p.Worn.Head = null;
            p.Worn.Hand = null;
            p.Worn.Body = null;
            p.Advance(1);
            Check(p.Health == hero.Health && p.Sanity < hero.Sanity && p.Hunger < hero.Hunger, "冬夜恢复原生存消耗但无温度伤害");
            float darkSanity = p.Sanity;
            p.Worn.Head = "garland";
            p.Advance(1);
            Check(p.Sanity > darkSanity, "花环继续抵消冬夜精神消耗");
            Section("角色与房屋");
            log.WriteLine($"PASS checks={checks} seasons=4 years=2");
            Debug.Log($"[IslandClimate] PASS checks={checks} seasons=4 years=2, report={Report}");
        }
    }
}
