using System.Collections.Generic;

namespace ET.Client
{
    [EnableClass]
    public sealed class IslandPlan
    {
        public IslandTool Tool;
        public int Rotation;
        public int Anchor = -1;
        public int End = -1;
        public int Bricks;
        public int Doors;
        public int Fires;
        public string Error;
        public readonly List<int> Cells = new List<int>(32);
        public readonly List<IslandBlock> Blocks = new List<IslandBlock>(32);
        public readonly HashSet<int> Invalid = new HashSet<int>();
        public readonly HashSet<int> Cover = new HashSet<int>();
    }
}
