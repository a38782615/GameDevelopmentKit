using System;
using Unity.Mathematics;
using static ET.Client.TidalKind;
using static ET.Client.TidalWorld;
using static ET.Client.TidalSampling;

namespace ET.Client
{
    public static class TidalPopulation
    {
        internal static void Populate(this TidalGeneration state)
        {
            TidalWorld world = state.World;
            world.Home = world.CoastPoint(world.Islands[0], 2.37) + new double2(84, -54);
            double bx = world.Home.x - 351, by = world.Home.y + 79;
            while (world.Level[Index(bx, by)] > -148)
            {
                bx -= 15;
                by += 7;
            }
            state.Place(Boat, bx, by, 1);
            TidalKind[] beach = { Palm, Palm, Crab, Shell, Flint, Wood, Grass, Star };
            foreach (TidalIsland island in world.Islands)
            {
                foreach (TidalKind kind in beach)
                {
                    for (int n = 0; n < 24; n++)
                    {
                        double angle = state.Next(0, Tau), r = state.Next(.58, 1.08);
                        double x = island.X + island.A * r * Math.Cos(angle);
                        double y = island.Y + island.B * r * Math.Sin(angle);
                        if (world.Area[Index(x, y)] == 6 && state.Place(kind, x, y, state.Next(.78, 1.17))) break;
                    }
                }
            }
            for (int zone = 0; zone < world.Zones.Length; zone++)
            {
                state.Token.ThrowIfCancellationRequested();
                state.Scatter(zone, world.Config.Zones[zone]);
            }

            // 伴生物使用独立随机流，不改变后续地表装饰与海浪的位置。
            uint saved = state.RandomState;
            state.RandomState = (uint)world.Seed + 87154u;
            int sources = world.Items.Count;
            for (int i = 0; i < sources; i++)
            {
                TidalItem item = world.Items[i];
                switch (item.Kind)
                {
                    case Palm: state.Dependent(item, Coconut, .7, 6); break;
                    case Crab: state.Dependent(item, Burrow, .75, 6); break;
                    case Kelp: state.Dependent(item, Mussel, .19, 2); break;
                    case Shell: state.Dependent(item, Limpet, .16, 6); break;
                }
            }
            state.RandomState = saved;
            world.Items.Sort((a, b) => a.Y.CompareTo(b.Y));
            for (int i = 0; i < world.Items.Count; i++)
            {
                TidalItem item = world.Items[i];
                world.Zones[item.Zone].Add(i);
                world.Counts[item.Zone, (int)item.Kind]++;
                world.Totals[(int)item.Kind]++;
            }
            for (int i = 0; i < 152000; i++)
            {
                double x = state.Next(-Width / 2, Width / 2);
                double y = state.Next(-Height / 2, Height / 2);
                int zone = world.Area[Index(x, y)];
                if (zone < 6 && state.Next() >= .17) continue;
                int k = (int)state.Next(0, 20);
                int variant = zone < 6 ? (k % 3 == 0 ? 1 : 0) :
                    zone == 6 || zone == 9 ? (k < 9 ? k + 5 : k < 18 ? 2 : 3) : 4;
                world.Details.Add(new TidalSample
                {
                    X = (float)x, Y = (float)y, Variant = variant, Size = (float)state.Next(.5, 1.4)
                });
            }
            world.Details.Sort((a, b) => a.Y.CompareTo(b.Y));
        }

        private static void Scatter(this TidalGeneration state, int zone, TidalZone rule)
        {
            TidalWorld world = state.World;
            for (double y = -Height / 2 + 30; y < Height / 2 - 30; y += rule.Step * .78)
            {
                for (double x = -Width / 2 + 30; x < Width / 2 - 30; x += rule.Step)
                {
                    double u = x + state.Next(-.46, .46) * rule.Step;
                    double v = y + state.Next(-.35, .35) * rule.Step;
                    int j = Index(u, v);
                    if (world.Area[j] != zone || state.Next() > rule.Probability * (1 + .5 * state.NoiseAt(u / 170, v / 125))) continue;
                    // 两次遍历避免为每个采样点分配候选列表。候选为空时也保留一次随机抽取。
                    int d = world.Level[j];
                    double total = 0;
                    foreach (TidalWeight weight in rule.Weights)
                    {
                        if (Accepts(weight.Kind, d)) total += weight.Weight;
                    }
                    double chance = state.Next() * total;
                    foreach (TidalWeight weight in rule.Weights)
                    {
                        TidalKind kind = weight.Kind;
                        if (!Accepts(kind, d)) continue;
                        chance -= weight.Weight;
                        if (chance > 0) continue;
                        bool placed = state.Place(kind, u, v, state.Next(.78, 1.17));
                        if (placed && Clusters(kind) && state.Next() < .61)
                        {
                            for (int n = 0; n < 3; n++)
                            {
                                double angle = state.Next(0, Tau);
                                double cx = u + Math.Cos(angle) * state.Next(29, 69);
                                double cy = v + Math.Sin(angle) * state.Next(22, 58);
                                if (world.Area[Index(cx, cy)] == zone) state.Place(kind, cx, cy, state.Next(.48, .78));
                            }
                        }
                        break;
                    }
                }
            }
        }

        private static void Dependent(this TidalGeneration state, TidalItem source, TidalKind kind, double chance, int zone)
        {
            if (source.Zone != zone || state.Next() > chance) return;
            TidalWorld world = state.World;
            for (int n = 0; n < 7; n++)
            {
                double angle = state.Next(0, Tau);
                double radius = source.Radius + world.Config.Species[(int)kind].Radius + state.Next(4, 24);
                double x = source.X + Math.Cos(angle) * radius;
                double y = source.Y + Math.Sin(angle) * radius * .81;
                int i = Index(x, y);
                if (world.Area[i] != zone || (kind == Limpet && world.Level[i] > 68)) continue;
                if (state.Place(kind, x, y, state.Next(.8, 1.09))) break;
            }
        }

        private static bool Place(this TidalGeneration state, TidalKind kind, double x, double y, double size)
        {
            TidalWorld world = state.World;
            int i = Index(x, y);
            if (!Accepts(kind, world.Level[i])) return false;
            double radius = size * world.Config.Species[(int)kind].Radius;
            int gx = (int)Math.Floor(x / 140), gy = (int)Math.Floor(y / 112);
            for (int a = gx - 2; a <= gx + 2; a++)
            {
                for (int b = gy - 2; b <= gy + 2; b++)
                {
                    if (!state.Grid.TryGetValue(a + 100 * b, out var neighbors)) continue;
                    foreach (TidalItem other in neighbors)
                    {
                        double dx = other.X - x, dy = (other.Y - y) * 1.34, gap = other.Radius + radius;
                        if (dx * dx + dy * dy < gap * gap) return false;
                    }
                }
            }
            int key = gx + 100 * gy;
            if (!state.Grid.TryGetValue(key, out var cell))
            {
                cell = new System.Collections.Generic.List<TidalItem>(4);
                state.Grid.Add(key, cell);
            }
            TidalItem item = new TidalItem
            {
                X = x, Y = y, Kind = kind, Size = size, Radius = radius, Zone = world.Area[i],
                Phase = state.Next(0, Tau), Variant = (int)state.Next(0, 5), Flip = state.Next() > .5 ? 1 : -1
            };
            if (kind == Boat) item.Flip = 1;
            // 边外的邻居参与碰撞检测，保留地图边缘的簇形，但不进入可见列表。
            cell.Add(item);
            if (Math.Abs(x) < Width / 2 - 5 && Math.Abs(y) < Height / 2 - 5) world.Items.Add(item);
            return true;
        }

        private static bool Accepts(TidalKind kind, int d) => kind switch
        {
            Palm => d > 78,
            Grass or Sprout or Chest => d > 45,
            Crab => d > 26 && d < 119,
            Star or Shell => d > 8 && d < 101,
            Wood => d > 14 && d < 149,
            Shoal => d < -75,
            _ => Math.Abs(d) > 24
        };

        private static bool Clusters(TidalKind kind) =>
            kind is Kelp or Reef or Grass or Bloom or Shell or Cap or Flint or Reed;
    }
}
