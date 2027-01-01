using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using static ET.Client.TidalWorld;

namespace ET.Client
{
    public static class TidalWorldGenerator
    {

        public static TidalConfig Parse(string json)
        {
            TidalConfig config = UnityEngine.JsonUtility.FromJson<TidalConfig>(json);
            if (config.Zones.Length != 11 || config.Species.Length != Enum.GetValues(typeof(TidalKind)).Length)
            {
                throw new FormatException("潮汐群岛配置与生成器版本不匹配");
            }
            for (int i = 0; i < config.Species.Length; i++)
            {
                if (!string.Equals(config.Species[i].Id, ((TidalKind)i).ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException($"物种索引 {i} 与图集不匹配");
                }
            }
            foreach (TidalZone zone in config.Zones)
            {
                for (int i = 0; i < zone.Weights.Length; i++)
                {
                    zone.Weights[i].Kind = (TidalKind)Enum.Parse(typeof(TidalKind), zone.Weights[i].Id, true);
                }
            }
            return config;
        }

        // 输入配置只读。整个构图流程可在线程池执行，只有上传纹理和网格需要 Unity 主线程。
        public static TidalWorld Generate(TidalConfig config, int seed, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var watch = Stopwatch.StartNew();
            TidalWorld world = new TidalWorld
            {
                Config = config, Seed = seed, Terrain = new byte[Length * 4], Chart = new byte[Length / 4],
                Totals = new int[config.Species.Length], Zones = new List<int>[config.Zones.Length],
                Counts = new int[config.Zones.Length, config.Species.Length]
            };
            for (int i = 0; i < world.Zones.Length; i++)
            {
                world.Zones[i] = new List<int>();
            }
            TidalGeneration state = new TidalGeneration { World = world, Token = token, RandomState = (uint)seed };
            for (int i = 0; i < state.Noise.Length; i++)
            {
                state.Noise[i] = (float)state.Next(-1, 1);
            }
            state.PlanIslands();
            state.Landscapes();
            state.Populate();
            state.Currents();
            world.GenerationMs = watch.ElapsedMilliseconds;
            return world;
        }
    }
}
