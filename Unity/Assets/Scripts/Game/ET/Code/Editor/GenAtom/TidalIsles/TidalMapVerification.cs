using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace ET.Client
{
    public static class TidalMapVerification
    {
        private const string Menu = "ET/GenAtom/Tidal Isles/Verify HTML seeds";
        private const string Report = "Temp/TidalIsles-Verification.txt";
        private static bool running;

        [MenuItem(Menu, true)]
        private static bool CanVerify() => !running && !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        public static void Verify() => VerifyAsync().Forget();

        private static async UniTask VerifyAsync()
        {
            running = true;
            try
            {
                File.WriteAllText(Report, "Running\n");
                TidalConfig config = TidalWorldGenerator.Parse(File.ReadAllText("Assets/Res/Texture/TidalIsles/Atlas.json"));
                JArray cases = (JArray)JObject.Parse(File.ReadAllText("../Tools/TidalIsles/unity-reference.json"))["Cases"];
                int passed = 0;
                foreach (JObject sample in cases)
                {
                    int seed = sample.Value<int>("Seed");
                    TidalWorld world = await UniTask.RunOnThreadPool(() => TidalWorldGenerator.Generate(config, seed, CancellationToken.None));
                    uint grid = 2166136261u, items = 2166136261u;
                    foreach (byte zone in world.Area) Mix(ref grid, zone);
                    foreach (TidalItem item in world.Items)
                    {
                        Mix(ref items, (int)item.Kind);
                        Mix(ref items, item.Zone);
                        Mix(ref items, (int)Math.Floor(item.X * 1000 + .5));
                        Mix(ref items, (int)Math.Floor(item.Y * 1000 + .5));
                        Mix(ref items, (int)Math.Floor(item.Size * 1e6 + .5));
                        Mix(ref items, (int)Math.Floor(item.Phase * 1e6 + .5));
                        Mix(ref items, item.Variant);
                        Mix(ref items, item.Flip);
                    if (item.Zone != world.Area[TidalSampling.Index(item.X, item.Y)])
                            throw new InvalidDataException($"种子 {seed} 物件脚下的生态区不一致");
                    }
                    bool match = grid == sample.Value<uint>("Grid") && items == sample.Value<uint>("Items")
                                 && world.Items.Count == sample.Value<int>("Count") && world.Islands.Count == sample.Value<int>("Islands")
                                 && world.Details.Count == sample.Value<int>("Details") && world.Breakers.Count == sample.Value<int>("Breakers")
                                 && world.Glints.Count == sample.Value<int>("Glints") && world.Swells.Count == sample.Value<int>("Swells");
                    if (match) passed++;
                    File.AppendAllText(Report, $"{seed} match={match} grid={grid} items={items} count={world.Items.Count} " +
                        $"islands={world.Islands.Count} details={world.Details.Count} breakers={world.Breakers.Count} " +
                        $"swells={world.Swells.Count} glints={world.Glints.Count} ms={world.GenerationMs}\n");
                }
                if (passed != cases.Count || passed == 0) throw new InvalidDataException($"通过 {passed}/{cases.Count} 组");
                File.AppendAllText(Report, $"PASS {passed}/{cases.Count}\n");
                Debug.Log($"潮汐群岛已通过 {passed} 组 HTML 种子校验。报告见 {Report}");
            }
            catch (Exception error)
            {
                File.AppendAllText(Report, $"FAIL {error}\n");
                Debug.LogException(error);
            }
            finally
            {
                running = false;
            }
        }

        private static void Mix(ref uint value, int n) => value = unchecked((value ^ (uint)n) * 16777619u);
    }
}
