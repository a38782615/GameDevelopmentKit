using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Client
{
    // 只保存本局动态信息。种子生成的 TidalWorld 和航图导出保持不变。
    [EnableClass]
    public sealed class IslandSite
    {
        public const int Size = 40;
        public const int Half = Size / 2;
        public const int Columns = TidalWorld.Width / Size;
        public const int Rows = TidalWorld.Height / Size;
        public const int Count = Columns * Rows;
        public const int MinimumArea = 10;
        public const float PlayerRadius = 11;
        public const float CrabRange = 22;
        public const string BrickId = "brick";
        public const string DoorId = "door";
        public const string FireId = "campfire";

        public TidalWorld World;
        public readonly IslandBlock[] Blocks = new IslandBlock[Count];
        public readonly List<int> Pieces = new List<int>(64);
        public readonly Dictionary<int, IslandCampfire> Fires = new Dictionary<int, IslandCampfire>();
        public readonly Stack<float> RecoveredFuel = new Stack<float>();
        public readonly int[] Areas = new int[Count];
        public readonly List<int> Floor = new List<int>(64);
        public readonly int[] Regions = new int[Count];
        public readonly List<int> Queue = new List<int>(128);
        public int Rooms;
        public int SmallRoom;
        public int WetRooms;
        public int Revision;

        // 同一物件登记到其碰撞轮廓涉及的所有格子。移动沙蟹额外登记整个活动带。
        public readonly List<int>[] Nearby = new List<int>[Count];
        public float2[] Centers;
        public float2[] Radii;
        public bool[] Covered;
        public readonly List<int> Crabs = new List<int>();
        public readonly List<int> Jellies = new List<int>();
        public readonly List<int> FireflyPlants = new List<int>();
        public readonly List<int> Waiting = new List<int>();
        public readonly IslandRoute Route = new IslandRoute();
    }
}
