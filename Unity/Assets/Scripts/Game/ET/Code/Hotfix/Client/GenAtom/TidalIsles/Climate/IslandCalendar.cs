using System;
using Unity.Mathematics;
using static ET.Client.IslandClimate;

namespace ET.Client
{
    public static class IslandCalendar
    {
        public static string PhaseName(IslandPhase phase) =>
            phase == IslandPhase.Day ? "白天" : phase == IslandPhase.Dusk ? "黄昏" : "黑夜";

        public static string ClockText(this IslandClimate c)
        {
            int minute = ((int)(c.DayProgress * 1440) + 360) % 1440;
            return $"{minute / 60:00}:{minute % 60:00}";
        }

        public static void ReadDate(this IslandClimate c, double seconds)
        {
            double days = math.max(0, seconds) / DaySeconds;
            int whole = (int)math.floor(days);
            double date = days % c.YearDays;
            c.Day = whole + 1;
            c.Year = whole / c.YearDays + 1;
            c.DayProgress = (float)(days - whole);
            int before = 0;
            for (int i = 0; i < Seasons; i++)
            {
                int length = c.Cycle[i].Days;
                if (date >= before + length) { before += length; continue; }
                c.SeasonIndex = i;
                c.Season = c.Cycle[i];
                c.SeasonDay = (int)math.floor(date - before) + 1;
                c.SeasonProgress = (float)((date - before) / length);
                break;
            }
            // 昼夜长度逐日变化，同一天的分界保持固定。季中使用配置，季节交界取相邻季节的平均。
            float part = (c.SeasonDay - .5f) / c.Season.Days;
            int other = (c.SeasonIndex + (part < .5f ? Seasons - 1 : 1)) % Seasons;
            DRIslandSeason adjacent = c.Cycle[other];
            float blend = math.abs(part - .5f);
            int day = (int)math.round(math.lerp(c.Season.DaySegments, adjacent.DaySegments, blend));
            int night = (int)math.round(math.lerp(Segments - c.Season.DaySegments - c.Season.DuskSegments,
                Segments - adjacent.DaySegments - adjacent.DuskSegments, blend));
            c.DuskStart = day / (float)Segments;
            c.NightStart = 1 - night / (float)Segments;
            c.Phase = c.DayProgress < c.DuskStart ? IslandPhase.Day :
                c.DayProgress < c.NightStart ? IslandPhase.Dusk : IslandPhase.Night;
            // 季中温度之间连续插值，太阳升落带来温差。降水再略微降低环境温度。
            float t = math.abs(c.SeasonProgress - .5f);
            t = t * t * (3 - 2 * t);
            c.Temperature = math.lerp(c.Season.Temperature, adjacent.Temperature, t) +
                4 * math.cos((c.DayProgress - .32f) * math.PI * 2) - c.Intensity * 2;
            c.Wind = c.Season.Wind * (.8f + .2f * math.sin((float)(seconds % 1000) * .031f));
        }

        public static IslandPhase Period(this IslandSurvivor p)
        {
            if (p.Climate != null) return p.Climate.Phase;
            float part = p.Age % DaySeconds / DaySeconds;
            return part < .6f ? IslandPhase.Day : part < .75f ? IslandPhase.Dusk : IslandPhase.Night;
        }

        public static float NightSeconds(this IslandSurvivor p) =>
            DaySeconds * (1 - (p.Climate?.NightStart ?? .75f));

        public static void Validate(this DRIslandSeason season)
        {
            if (season.Days < 1 || season.Days > 365 || season.DaySegments < 1 || season.DuskSegments < 1 ||
                season.DaySegments + season.DuskSegments >= Segments || !math.isfinite(season.Temperature) ||
                !math.isfinite(season.MoistureGain) || season.MoistureGain <= 0 ||
                !math.isfinite(season.RainMin) || !math.isfinite(season.RainMax) || season.RainMin < 1 || season.RainMax < season.RainMin ||
                !math.isfinite(season.PeakMin) || !math.isfinite(season.PeakMax) ||
                season.PeakMin <= 0 || season.PeakMax > 1 || season.PeakMin > season.PeakMax ||
                !math.isfinite(season.SnowRate) || !math.isfinite(season.MeltRate) || !math.isfinite(season.Wind) ||
                season.SnowRate < 0 || season.MeltRate < 0 || season.Wind < 0)
                throw new InvalidOperationException($"季节配置无效 {season.Id}");
        }
    }
}
