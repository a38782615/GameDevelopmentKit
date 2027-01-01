using System;
using System.Runtime.CompilerServices;
using Unity.Mathematics;
using static ET.Client.TidalWorld;

namespace ET.Client
{
    public static class TidalSampling
    {
        public const double Tau = Math.PI * 2;

        // Mulberry32 的无符号溢出语义必须与原页面的 Math.imul 和 >>> 一致。
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double Next(this TidalGeneration state, double a = 0, double b = 1)
        {
            unchecked
            {
                uint n = state.RandomState += 0x6D2B79F5u;
                n = (n ^ (n >> 15)) * (1u | n);
                n ^= n + (n ^ (n >> 7)) * (61u | n);
                return a + (b - a) * ((n ^ (n >> 14)) / 4294967296.0);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double NoiseAt(this TidalGeneration state, double x, double y)
        {
            int u = (int)Math.Floor(x);
            int w = (int)Math.Floor(y);
            int i = (u + 256 * w) & 65535;
            x -= u;
            y -= w;
            x *= x * (3 - 2 * x);
            y *= y * (3 - 2 * y);
            float[] v = state.Noise;
            return (v[i] * (1 - x) + v[(i + 1) & 65535] * x) * (1 - y)
                 + (v[(i + 256) & 65535] * (1 - x) + v[(i + 257) & 65535] * x) * y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Index(double x, double y)
        {
            int column = (int)Math.Floor(x / Spacing + Columns / 2 + .5);
            int row = (int)Math.Floor(y / Spacing + Rows / 2 + .5);
            return Math.Max(0, Math.Min(Columns - 1, column)) + Columns * Math.Max(0, Math.Min(Rows - 1, row));
        }

        internal static double2 CoastPoint(this TidalWorld world, TidalIsland island, double angle)
        {
            double x = island.A * Math.Cos(angle);
            double y = island.B * Math.Sin(angle);
            double a = .36, b = 1.56;
            for (int i = 0; i < 10; i++)
            {
                double t = (a + b) * .5;
                if (world.Level[Index(island.X + x * t, island.Y + y * t)] < 0)
                {
                    b = t;
                }
                else
                {
                    a = t;
                }
            }
            return new double2(island.X + x * a, island.Y + y * a);
        }
    }
}
