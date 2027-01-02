namespace ET.Client
{
    // 独立于围墙网格，篝火占用落脚点，但不分割房间和屋顶。
    [EnableClass]
    public sealed class IslandCampfire
    {
        public const float Capacity = 360;
        public const float InitialFuel = 180;
        public const float Reach = 92;
        public const float Range = 310;
        public float Fuel = InitialFuel;
        public bool Burning = true;
    }
}
