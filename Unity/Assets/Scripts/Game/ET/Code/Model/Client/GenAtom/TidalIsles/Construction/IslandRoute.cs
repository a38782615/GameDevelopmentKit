using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Client
{
    [EnableClass]
    public sealed class IslandRoute
    {
        public readonly List<float2> Points = new List<float2>(16);
        public int Cursor;
        public int Revision;
        public int Replans;
        public readonly Dictionary<int, IslandNode> Nodes = new Dictionary<int, IslandNode>(256);
        public readonly List<int> Heap = new List<int>(128);
    }
}
