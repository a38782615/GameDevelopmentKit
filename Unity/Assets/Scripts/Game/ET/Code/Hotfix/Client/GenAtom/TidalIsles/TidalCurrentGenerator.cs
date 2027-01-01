using System;
using Unity.Mathematics;
using static ET.Client.TidalWorld;
using static ET.Client.TidalSampling;

namespace ET.Client
{
    public static class TidalCurrentGenerator
    {
        internal static void Currents(this TidalGeneration state)
        {
            TidalWorld world = state.World;
            foreach (TidalIsland island in world.Islands)
            {
                state.Token.ThrowIfCancellationRequested();
                int count = (int)Math.Floor(Tau * island.A / 8 + .5);
                var coast = new double2[count];
                var edge = new float4[count];
                for (int i = 0; i < count; i++) coast[i] = world.CoastPoint(island, i * Tau / count);
                for (int i = 0; i < count; i++)
                {
                    double2 p = default, tangent = default;
                    for (int j = -2; j <= 2; j++) p += coast[(i + j + count) % count] / 5;
                    for (int j = 2; j <= 7; j++) tangent += coast[(i + j) % count] - coast[(i - j + count) % count];
                    double2 normal = math.normalizesafe(new double2(tangent.y, -tangent.x));
                    edge[i] = new float4((float2)p, (float2)normal);
                }
                for (int i = 0; i < count;)
                {
                    int length = (int)state.Next(12, 31);
                    var points = new float4[length + 1];
                    for (int j = 0; j <= length; j++) points[j] = edge[(i + j) % count];
                    world.Breakers.Add(new TidalBreaker
                    {
                        Points = points, Phase = (float)state.Next(0, Tau), Offset = (float)state.Next(0, 14)
                    });
                    i += length - 3;
                }
            }
            for (int i = 0; i < 16400; i++)
            {
                double x = state.Next(-Width / 2, Width / 2);
                double y = state.Next(-Height / 2, Height / 2);
                int depth = world.Level[Index(x, y)];
                if (depth > -25) continue;
                world.Glints.Add(new TidalSample
                {
                    X = (float)x, Y = (float)y, Phase = (float)state.Next(0, Tau), Size = (float)state.Next(.36, 1.35)
                });
                if (depth >= -193 || state.Next() >= .092) continue;
                world.Swells.Add(new TidalSample
                {
                    X = (float)x, Y = (float)y, Phase = (float)state.Next(0, Tau), Size = (float)state.Next(.63, 1.38)
                });
            }
            world.Glints.Sort((a, b) => a.Y.CompareTo(b.Y));
        }
    }
}
