using System.Collections.Generic;
using System.Threading;

namespace ET.Client
{
    [EnableClass]
    public sealed class TidalGeneration
    {
        // 每次构图都有自己的随机状态、工作缓冲和取消令牌，后台线程不访问 ET 实体。
        public TidalWorld World;
        public CancellationToken Token;
        public uint RandomState;
        public readonly float[] Noise = new float[65536];
        public readonly byte[] Owner = new byte[TidalWorld.Length];
        public readonly Dictionary<int, List<TidalItem>> Grid = new Dictionary<int, List<TidalItem>>();
    }
}
