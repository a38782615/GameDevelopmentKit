using Unity.Mathematics;

namespace ET.Client
{
    public static class IslandBioluminescence
    {
        // 只参与局部可见度，不计入手持灯、篝火的生存保护范围。
        public static float FireflyActivity(this IslandClimate c)
        {
            if (c.Season.Id != "summer" || c.Phase == IslandPhase.Day) return 0;
            return math.smoothstep(0, .85f, 1 - c.Daylight()) * (1 - .52f * c.Intensity);
        }

        public static bool Habitat(this IslandSurvivor p, int index) =>
            !p.Absent(index) && !p.Site.UnderRoof(p.Site.Centers[index]);

        public static int GroupSize(TidalItem plant) => 2 + (int)(plant.Phase * 13) % 3;

        public static bool Flight(this IslandSite site, int index, int member, float time, float activity,
            out IslandFirefly fly)
        {
            fly = default;
            float seed = (float)site.World.Items[index].Phase * 5.71f + member * 2.39996f;
            float angle = time * (.49f + .14f * math.sin(seed * 1.61f)) + seed;
            float2 center = site.Centers[index];
            float2 drift = new float2(32 * math.sin(angle) + 13 * math.cos(angle * 1.7f + seed),
                16 * math.cos(angle * 1.43f) + 9 * math.sin(angle * 2.8f - seed));
            float2 point = center + drift;
            // 海岸和屋墙截断活动范围。退回植株附近，避免穿墙和在边界一闪一灭。
            for (int i = 0; i < 4; i++)
            {
                if (site.World.Level[TidalSampling.Index(point.x, point.y)] >= 0 && !site.UnderRoof(point) &&
                    site.Reaches(center, point, 60)) break;
                if (i == 3) return false;
                point = math.lerp(center, point, .5f);
            }
            float flash = .5f + .5f * math.sin(time * (2.1f + .51f * math.cos(seed)) + seed * 1.7f);
            fly.Plant = index;
            fly.Position = point;
            fly.Intensity = activity * (.13f + .87f * flash * flash);
            fly.Beat = math.sin(time * 27 + seed);
            fly.Scale = .113f + .019f * math.cos(seed * 11);
            if (math.cos(angle) < 0) fly.Scale = -fly.Scale;
            return true;
        }

        public static float BellBeat(TidalItem jelly, float time) => (time + (float)jelly.Phase) * 2;
        public static float BellLift(float beat) => 8 + 2.3f * math.sin(beat);
        public static float BellGlow(float beat) => .74f + .21f * math.sin(beat + .6f);
    }
}
