using Unity.Mathematics;
using static ET.Client.IslandCollision;

namespace ET.Client
{
    public static class IslandFireTending
    {
        public static string Tend(this IslandSurvivor p, int cell, bool feed)
        {
            if (p.Health <= 0 || !p.Site.Fires.TryGetValue(cell, out var fire) ||
                !p.Site.Reaches(Center(cell), p.Position, IslandCampfire.Reach)) return "走到篝火旁再操作";
            if (feed || fire.Fuel <= 0)
            {
                if (!p.Survival && fire.Fuel > 0) return "自由模式下篝火不消耗燃料";
                if (fire.Fuel >= IslandCampfire.Capacity - 1) return "柴火已满";
                string id = p.Quantity("wood") > 0 ? "wood" : "twig";
                if (p.Quantity(id) == 0) return "需要一份木料或枝条";
                p.Take(id, 1);
                fire.Fuel = math.min(IslandCampfire.Capacity, fire.Fuel + (id == "wood" ? 120 : 45));
                fire.Burning = true;
                return $"添入{IslandSurvival.Gear(id).Name}  •  剩余 {math.ceil(fire.Fuel):0} 秒";
            }
            fire.Burning = !fire.Burning;
            return fire.Burning ? "篝火已点燃" : "篝火已熄灭，保留剩余燃料";
        }
    }
}
