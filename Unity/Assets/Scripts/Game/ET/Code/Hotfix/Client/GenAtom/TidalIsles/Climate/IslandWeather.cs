using Unity.Mathematics;
using static ET.Client.IslandClimate;

namespace ET.Client
{
    public static class IslandWeather
    {
        public static string SkyName(this IslandClimate c) => c.Intensity <= .01f ?
            c.Clouds > .4f && c.Mode != IslandSky.Clear ? "多云" : "晴" :
            c.Snowing ? c.Intensity > .6f ? "大雪" : "小雪" : c.Intensity > .65f ? "大雨" : "小雨";

        private static float Random01(this IslandClimate c)
        {
            uint x = c.Random;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            c.Random = x;
            return (x >> 8) / 16777216f;
        }

        public static IslandClimate Begin(int seed)
        {
            var table = Tables.Instance.DTIslandSeason;
            var c = new IslandClimate
            {
                Cycle = new[] { table.Get("autumn"), table.Get("winter"), table.Get("spring"), table.Get("summer") },
                Random = unchecked((uint)seed ^ 0xa9e37c5b)
            };
            if (c.Random == 0) c.Random = 1;
            foreach (DRIslandSeason season in c.Cycle) { season.Validate(); c.YearDays += season.Days; }
            c.Moisture = .18f;
            c.Limit = math.lerp(.8f, 1.4f, c.Random01());
            c.ReadDate(0);
            return c;
        }

        private static void Natural(this IslandClimate c)
        {
            if (!c.Precipitating)
            {
                float variation = .65f + .35f * math.abs(math.cos(c.SeasonProgress * math.PI));
                c.Moisture = math.min(c.Limit, c.Moisture + c.Season.MoistureGain * variation / DaySeconds);
                if (c.Moisture < c.Limit) return;
                c.Precipitating = true;
                c.EventTime = 0;
                c.EventDuration = math.lerp(c.Season.RainMin, c.Season.RainMax, c.Random01());
                c.Peak = math.lerp(c.Season.PeakMin, c.Season.PeakMax, c.Random01());
                c.Showers++;
            }
            c.EventTime++;
            c.Moisture = c.Limit * math.saturate(1 - c.EventTime / c.EventDuration);
            if (c.EventTime < c.EventDuration) return;
            c.Precipitating = false;
            c.Moisture = 0;
            c.Limit = math.lerp(.8f, 1.4f, c.Random01());
        }

        private static void Sample(this IslandClimate c)
        {
            if (c.Mode != IslandSky.Auto)
            {
                c.Snowing = c.Mode == IslandSky.Snow;
                c.Intensity = c.Mode == IslandSky.Clear ? 0 : .78f;
                return;
            }
            // 雨雪采用不同的升温、降温阈值，避免零度附近每秒切换一次粒子。
            bool winter = c.Season.Id == "winter";
            if (c.Snowing && c.Temperature > (winter ? 10 : 0)) c.Snowing = false;
            else if (!c.Snowing && c.Temperature < (winter ? 2 : -8)) c.Snowing = true;
            float portion = c.Precipitating ? math.saturate(c.EventTime / c.EventDuration) : 0;
            c.Intensity = c.Precipitating ? c.Peak * (.12f + .88f * math.sin(portion * math.PI)) : 0;
        }

        // 按整秒积分，大步长快进与普通帧率使用同一条降水轨迹，不占用地图生成器的随机流。
        public static void Tick(this IslandClimate c, float dt)
        {
            if (c == null || !math.isfinite(dt) || dt <= 0) return;
            c.Seconds += dt;
            while (c.Simulated + 1 <= c.Seconds)
            {
                c.Simulated++;
                c.ReadDate(c.Simulated);
                c.Natural();
                c.Sample();
                c.Clouds = math.lerp(c.Clouds, math.max(c.Intensity > 0 ? .82f : 0, .6f * c.Moisture / c.Limit), .035f);
                if (c.Intensity > 0 && c.Snowing)
                    c.Snow = math.saturate(c.Snow + c.Season.SnowRate * c.Intensity);
                else if (c.Temperature > 0)
                    c.Snow = math.max(0, c.Snow - (.0015f + c.Temperature * c.Season.MeltRate));
                float rain = c.Snowing ? 0 : c.Intensity;
                c.Wetness = math.saturate(c.Wetness + rain * .008f - .0016f -
                    (c.Temperature > 20 ? .001f : 0));
            }
            c.ReadDate(c.Seconds);
        }

        public static void SetSky(this IslandClimate c, IslandSky sky)
        {
            c.Mode = sky;
            c.Sample();
        }

        public static void SetSeason(this IslandClimate c, int season)
        {
            if ((uint)season >= Seasons) return;
            int start = (c.Year - 1) * c.YearDays;
            for (int i = 0; i < season; i++) start += c.Cycle[i].Days;
            // 从季中预览，能直接看见最典型的冬冷夏热，关闭面板后继续自然推进。
            c.Seconds = (start + c.Cycle[season].Days / 2) * (double)DaySeconds + .28 * DaySeconds;
            c.Simulated = math.floor(c.Seconds);
            c.ReadDate(c.Seconds);
            c.Sample();
        }

        public static void SetPhase(this IslandClimate c, IslandPhase phase)
        {
            double day = math.floor(c.Seconds / DaySeconds) * DaySeconds;
            float progress = phase == IslandPhase.Day ? c.DuskStart * .45f :
                phase == IslandPhase.Dusk ? c.DuskStart + (c.NightStart - c.DuskStart) * .32f :
                c.NightStart + (1 - c.NightStart) * .43f;
            c.Seconds = day + progress * DaySeconds;
            c.Simulated = math.floor(c.Seconds);
            c.ReadDate(c.Seconds);
            c.Sample();
        }

        public static void NextDay(this IslandClimate c)
        {
            c.Seconds = (math.floor(c.Seconds / DaySeconds) + 1) * DaySeconds;
            c.Simulated = c.Seconds;
            c.ReadDate(c.Seconds);
            c.Sample();
        }
    }
}
