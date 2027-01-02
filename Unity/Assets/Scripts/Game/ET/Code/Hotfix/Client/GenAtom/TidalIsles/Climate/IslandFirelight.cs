using Unity.Mathematics;
using static ET.Client.IslandCollision;
using static ET.Client.IslandSite;

namespace ET.Client
{
    public static class IslandFirelight
    {
        public static float HandRange(this DRIslandItem item) =>
            item == null || item.Light <= 0 ? 0 : item.Id == "lamp" ? 245 : 178;

        public static float Radius(this IslandCampfire fire) => !fire.Burning || fire.Fuel <= 0 ? 0 :
            IslandCampfire.Range * math.lerp(.48f, 1, math.saturate(fire.Fuel / 45));

        public static float Daylight(this IslandClimate c)
        {
            if (c.Phase == IslandPhase.Night) return 0;
            if (c.Phase == IslandPhase.Dusk) return 1 - math.smoothstep(c.DuskStart, c.NightStart, c.DayProgress);
            // 黎明只占新一天开头，夜晚最后一秒也不提前漏光。
            return c.Day == 1 ? 1 : math.smoothstep(0, .016f, c.DayProgress);
        }

        private static bool Opaque(IslandSite site, int x, int y)
        {
            int cell = At(x, y);
            return cell >= 0 && site.Blocks[cell] is IslandBlock.Brick or IslandBlock.Door;
        }

        // 从光源所在格沿单位方向跨越栅格边界。命中墙角时同时检查两侧，避免斜向漏光。
        // 表现层可以照亮墙的可见表面，交互及生存判定严格停在墙前。
        public static float CastLight(this IslandSite site, float2 origin, float2 direction, float range, float surface = 0)
        {
            if (site.Pieces.Count == 0) return range;
            int cell = Cell(origin);
            if (cell < 0) return range;
            int x = cell % Columns, y = cell / Columns;
            int sx = direction.x < 0 ? -1 : 1, sy = direction.y < 0 ? -1 : 1;
            float2 step = 1 / math.max(math.abs(direction), 1e-8f);
            float2 offset = (Center(cell) - origin) * new float2(sx, sy);
            float2 next = (offset + Half) * step;
            step *= Size;
            bool face = false;
            float stop = range;
            while (math.min(next.x, next.y) < stop)
            {
                float distance = math.min(next.x, next.y);
                bool vertical = next.x < next.y;
                if (math.abs(next.x - next.y) < .0001f)
                {
                    if (!face && (Opaque(site, x + sx, y) || Opaque(site, x, y + sy)) &&
                        !Opaque(site, x + sx, y + sy)) return distance;
                    x += sx;
                    y += sy;
                    next += step;
                }
                else if (vertical)
                {
                    x += sx;
                    next.x += step.x;
                }
                else
                {
                    y += sy;
                    next.y += step.y;
                }
                bool solid = Opaque(site, x, y);
                if (face && !solid) return distance;
                if (!solid || face) continue;
                if (surface <= 0) return distance;
                // 以墙面法向计算照亮的厚度。允许沿同一墙面跨过砖缝，绝不越过墙背。
                face = true;
                float normal = math.abs(vertical ? direction.x : direction.y);
                stop = math.min(range, distance + surface / math.max(.5f, normal));
            }
            return stop;
        }

        public static bool Reaches(this IslandSite site, float2 source, float2 point, float radius)
        {
            float2 delta = point - source;
            float d2 = math.lengthsq(delta);
            if (radius <= 0 || d2 >= radius * radius) return false;
            if (site.Pieces.Count == 0 || d2 < .0001f) return true;
            float distance = math.sqrt(d2);
            return site.CastLight(source, delta / distance, distance) >= distance;
        }

        public static bool Firelit(this IslandSite site, float2 point)
        {
            if (site == null || site.Fires.Count == 0) return false;
            foreach (var pair in site.Fires)
                if (pair.Value.Burning && site.Reaches(Center(pair.Key), point, pair.Value.Radius())) return true;
            return false;
        }

        public static int NearestFire(this IslandSurvivor p)
        {
            int best = -1;
            if (p.Site.Fires.Count == 0) return best;
            float distance = IslandCampfire.Reach;
            foreach (int cell in p.Site.Fires.Keys)
            {
                float2 at = Center(cell);
                if (!p.Site.Reaches(at, p.Position, distance)) continue;
                distance = math.distance(p.Position, at);
                best = cell;
            }
            return best;
        }

        internal static void Burn(this IslandSite site, float dt)
        {
            if (site == null || site.Fires.Count == 0) return;
            foreach (var fire in site.Fires.Values)
            {
                if (!fire.Burning) continue;
                fire.Fuel = math.max(0, fire.Fuel - dt);
                if (fire.Fuel <= 0) fire.Burning = false;
            }
        }
    }
}
