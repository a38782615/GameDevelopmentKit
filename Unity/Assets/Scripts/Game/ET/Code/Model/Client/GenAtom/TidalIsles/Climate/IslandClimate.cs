namespace ET.Client
{
    // 世界日历与气候。预览日历不回拨人物的采集再生计时，也不重置建筑和背包。
    [EnableClass]
    public sealed class IslandClimate
    {
        public const int DaySeconds = 480;
        public const int Segments = 16;
        public const int Seasons = 4;

        public DRIslandSeason[] Cycle;
        public DRIslandSeason Season;
        public int SeasonIndex;
        public int Day = 1;
        public int Year = 1;
        public int SeasonDay = 1;
        public int YearDays;
        public float SeasonProgress;
        public float DayProgress;
        public float DuskStart;
        public float NightStart;
        public IslandPhase Phase;
        public double Seconds;
        public double Simulated;
        public float Speed = 1;

        public uint Random;
        public IslandSky Mode;
        public bool Precipitating;
        public bool Snowing;
        public float Moisture;
        public float Limit;
        public float EventTime;
        public float EventDuration;
        public float Peak;
        public float Intensity;
        public float Clouds;
        public float Temperature;
        public float Snow;
        public float Wetness;
        public float Wind;
        public int Showers;
    }
}
