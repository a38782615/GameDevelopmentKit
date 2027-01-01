using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Client
{
    [EnableClass]
    public sealed class TidalWorld
    {
        public const int Width = 10080;
        public const int Height = 7200;
        public const int Spacing = 5;
        public const int Columns = Width / Spacing;
        public const int Rows = Height / Spacing;
        public const int Length = Columns * Rows;

        public int Seed;
        public double2 Home;
        public TidalConfig Config;
        public readonly short[] Level = new short[Length];
        public readonly byte[] Area = new byte[Length];
        public readonly List<TidalIsland> Islands = new List<TidalIsland>(24);
        public readonly List<TidalItem> Items = new List<TidalItem>(6200);
        public readonly List<TidalSample> Details = new List<TidalSample>(62000);
        public readonly List<TidalSample> Glints = new List<TidalSample>(13000);
        public readonly List<TidalSample> Swells = new List<TidalSample>(1000);
        public readonly List<TidalBreaker> Breakers = new List<TidalBreaker>(650);
        public int[] Totals;
        public List<int>[] Zones;
        public int[,] Counts;

        // CPU 侧仅持有到上传完成。地表的 alpha 通道存放生态区编号。
        public byte[] Terrain;
        public byte[] Chart;
        public long GenerationMs;
    }
}
