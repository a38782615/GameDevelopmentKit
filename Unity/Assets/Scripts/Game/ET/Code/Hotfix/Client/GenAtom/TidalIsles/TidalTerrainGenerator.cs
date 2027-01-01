using System;
using System.Runtime.CompilerServices;
using static ET.Client.TidalWorld;
using static ET.Client.TidalSampling;

namespace ET.Client
{
    public static class TidalTerrainGenerator
    {
        internal static void PlanIslands(this TidalGeneration state)
        {
            var islands = state.World.Islands;
            islands.Add(new TidalIsland { X = 650, Y = -420, A = 960, B = 660 });
            for (int trial = 0; trial < 1800 && islands.Count < 24; trial++)
            {
                double a = state.Next(335, trial < 160 ? 812 : 535);
                double b = a * state.Next(.62, .94);
                double x = state.Next(-Width / 2 + a + 225, Width / 2 - a - 225);
                double y = state.Next(-Height / 2 + b + 190, Height / 2 - b - 190);
                bool free = true;
                foreach (TidalIsland island in islands)
                {
                    double dx = (island.X - x) / (island.A + a + 400);
                    double dy = (island.Y - y) / (island.B + b + 315);
                    if (dx * dx + dy * dy >= 1) continue;
                    free = false;
                    break;
                }
                if (!free) continue;
                islands.Add(new TidalIsland
                {
                    X = x, Y = y, A = a, B = b,
                    Recipe = islands.Count < 8 ? islands.Count : (int)state.Next(0, 8)
                });
            }
            Array.Fill(state.World.Level, (short)-680);
            for (int i = 0; i < islands.Count; i++)
            {
                state.Token.ThrowIfCancellationRequested();
                state.Rasterize(islands[i], i);
            }
        }

        private static void Rasterize(this TidalGeneration state, TidalIsland island, int id)
        {
            double x = island.X, y = island.Y, a = island.A, b = island.B;
            double phi = state.Next(0, Tau);
            double sinPhi = Math.Sin(phi), cosPhi = Math.Cos(phi);
            int frequency = (int)state.Next(3, 7);
            double radius = Math.Sqrt(a * b);
            double reach = 1.28 + 770 / radius;
            island.Mangrove = id > 0 && (id % 4 == 3 || island.Recipe == 6);
            island.Cells = new TidalCell[id == 0 ? 10 : 9];
            int[] types = state.World.Config.Recipes[island.Recipe].Types;
            for (int i = 0; i < 9; i++)
            {
                double angle = state.Next(0, Tau);
                double r = state.Next(.1, .85);
                island.Cells[i] = new TidalCell
                {
                    X = x + a * r * Math.Cos(angle), Y = y + b * r * Math.Sin(angle), Type = types[i % types.Length]
                };
            }
            if (id == 0) island.Cells[9] = new TidalCell { X = x - 300, Y = y + 120, Type = 7 };

            int firstX = Math.Max(0, (int)Math.Floor((x - a - 1080) / Spacing + Columns / 2));
            int lastX = Math.Min(Columns, (int)Math.Ceiling((x + a + 1080) / Spacing + Columns / 2));
            int firstY = Math.Max(0, (int)Math.Floor((y - b - 970) / Spacing + Rows / 2));
            int lastY = Math.Min(Rows, (int)Math.Ceiling((y + b + 970) / Spacing + Rows / 2));
            short[] levels = state.World.Level;
            for (int py = firstY; py < lastY; py++)
            {
                double dy = (py - Rows / 2) * Spacing - y;
                double ny = dy / b, v = dy + y;
                for (int px = firstX; px < lastX; px++)
                {
                    double dx = (px - Columns / 2) * Spacing - x;
                    double nx = dx / a, u = dx + x;
                    double len = Math.Sqrt(nx * nx + ny * ny);
                    if (len > reach) continue;
                    double warp = len == 0 ? 0 : Harmonics(nx / len, ny / len, sinPhi, cosPhi, frequency);
                    double r = (1 - len + warp * Clamp01(len * 1.8)) * radius;
                    if (r < -800) continue;
                    double d = r + state.NoiseAt(u / 177, v / 165) * 51 + state.NoiseAt(u / 65, v / 57) * 19
                               + state.NoiseAt(u / 24, v / 20) * 6 + state.NoiseAt(u / 11, v / 8) * 2.6;
                    int j = px + py * Columns;
                    if (d <= levels[j]) continue;
                    levels[j] = (short)Math.Floor(d + .5);
                    state.Owner[j] = (byte)(id + 1);
                }
            }
        }

        // 用单位向量的复数乘法得到 3 到 7 倍角，避免每个地形样本重复执行 atan2 和三次 sin。
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Harmonics(double c, double s, double sp, double cp, int frequency)
        {
            double c2 = c * c - s * s, s2 = 2 * c * s;
            double c3 = c2 * c - s2 * s, s3 = s2 * c + c2 * s;
            double c4 = c2 * c2 - s2 * s2, s4 = 2 * s2 * c2;
            double sin3 = s3 * cp + c3 * sp;
            double sin7 = (s3 * c4 + c3 * s4) * cp - (c3 * c4 - s3 * s4) * sp;
            double primary = frequency switch
            {
                3 => sin3,
                4 => s4 * cp + c4 * sp,
                5 => (s4 * c + c4 * s) * cp + (c4 * c - s4 * s) * sp,
                _ => 2 * s3 * c3 * cp + (c3 * c3 - s3 * s3) * sp
            };
            return .096 * primary + .056 * sin7 + .04 * sin3;
        }

        private static byte Habitat(this TidalGeneration state, int i, double x, double y, int d, double n, double w)
        {
            int id = state.Owner[i] - 1;
            if (d < 0)
            {
                if (d > -143 && id >= 0 && state.World.Islands[id].Mangrove && w > .04) return 5;
                if (d > -215 + 48 * w) return 2;
                if (d > -460 && n > .32) return 3;
                if (d < -465 && n < -.61) return 4;
                return (byte)(d < -510 + 140 * w ? 0 : 1);
            }
            TidalIsland island = state.World.Islands[id];
            if (d < (id == 0 ? 246 : Math.Min(144, island.B * .4)) + w * 55 + n * 32) return 6;
            double u = x + state.NoiseAt(y / 155, x / 106) * 81;
            double v = y + state.NoiseAt(x / 110, y / 168) * 68;
            double best = double.MaxValue;
            int type = 7;
            foreach (TidalCell cell in island.Cells)
            {
                double dx = cell.X - u, dy = cell.Y - v;
                double dist = dx * dx + dy * dy;
                if (dist >= best) continue;
                best = dist;
                type = cell.Type;
            }
            return (byte)type;
        }

        internal static void Landscapes(this TidalGeneration state)
        {
            TidalWorld world = state.World;
            for (int row = 0; row < Rows; row++)
            {
                if ((row & 31) == 0) state.Token.ThrowIfCancellationRequested();
                double y = (row - Rows / 2) * Spacing;
                for (int col = 0; col < Columns; col++)
                {
                    double x = (col - Columns / 2) * Spacing;
                    int i = row * Columns + col;
                    int d = world.Level[i];
                    double n = state.NoiseAt(x / 381, y / 310), w = state.NoiseAt((x + 960) / 185, y / 135);
                    byte zone = world.Area[i] = state.Habitat(i, x, y, d, n, w);
                    int[] p = world.Config.Zones[zone].Palette;
                    double v = state.NoiseAt(x / 56, y / 39), f = state.NoiseAt(x / 20, y / 14);
                    // 着色中的随机采样也属于种子序列，不能挪到 GPU 或跳过。
                    double light = n * 9 + w * 8 + v * 6 + f * 4 + state.Next(-3, 3);
                    double r = p[0], g = p[1], b = p[2];
                    if (d < 0)
                    {
                        double depth = Clamp01((-d + 48 * w) / 670);
                        double shallow = Clamp01(1 + d / 92.0), edge = Clamp01(1 + d / 27.0), coast = Clamp01(1 + d / 350.0);
                        r = 64 - 32 * depth + 86 * coast + 25 * shallow + 48 * edge;
                        g = 142 - 62 * depth + 56 * coast + 11 * shallow + 2 * edge;
                        b = 136 - 39 * depth - 4 * coast + 6 * shallow + 3 * edge;
                        if (zone == 3) { r += 5; g += 18; b += 25; }
                        if (zone == 4) { r += 2; g -= 12; b -= 12; }
                        if (zone == 5) { r -= 23; g -= 24; b -= 34; }
                        light += state.NoiseAt(x / 44, y / 9) * 3;
                    }
                    else if (zone == 6)
                    {
                        light += 12 * Clamp01(d / 75.0) - 9 - 13 * Clamp01(1 - d / 27.0) + 7 * state.NoiseAt(x / 107, y / 61);
                        b += 7 * Clamp01(d / 120.0);
                    }
                    else
                    {
                        light += 6 * v + f * 5 + state.Next(-4, 4);
                    }
                    int j = i * 4;
                    world.Terrain[j] = Byte(r + light);
                    world.Terrain[j + 1] = Byte(g + light);
                    world.Terrain[j + 2] = Byte(b + light * .78);
                    world.Terrain[j + 3] = zone;
                    if (((col | row) & 3) == 0) ChartPixel(world.Chart, col / 4, row / 4, d);
                }
            }
        }

        private static void ChartPixel(byte[] chart, int x, int y, int d)
        {
            int color = d < -390 ? 0x92af99 : d < -150 ? 0xa5b79a : d < 0 ? 0xc3c8a1 :
                d < 27 ? 0x543c25 : d < 130 ? 0xf8db95 : 0xa49952;
            int i = (x + y * (Columns / 4)) * 4;
            float shade = x % 42 == 0 || y % 42 == 0 ? .86f : 1;
            chart[i] = (byte)((color >> 16) * shade);
            chart[i + 1] = (byte)(((color >> 8) & 255) * shade);
            chart[i + 2] = (byte)((color & 255) * shade);
            chart[i + 3] = 255;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte Byte(double value) => (byte)(value < 0 ? 0 : value > 255 ? 255 : value + .5);
    }
}
