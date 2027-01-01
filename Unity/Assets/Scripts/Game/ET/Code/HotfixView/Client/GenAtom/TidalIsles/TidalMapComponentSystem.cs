using System;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game;
using TMPro;
using UnityEngine;
using UnityGameFramework.Extension;

namespace ET.Client
{
    [FriendOf(typeof(TidalMapComponent))]
    [EntitySystemOf(typeof(TidalMapComponent))]
    public static partial class TidalMapComponentSystem
    {
        private const string TexturePath = "Assets/Res/Texture/TidalIsles/";

        [EntitySystem]
        private static void Awake(this TidalMapComponent self, int seed)
        {
            self.Lifetime = new CancellationTokenSource();
            var view = self.View = new TidalMapView { Token = self.Lifetime.Token, Zoom = 1 };
            view.Resize();
            view.BuildAsync(seed).Forget();
        }

        [EntitySystem]
        private static void Update(this TidalMapComponent self)
        {
            TidalMapView view = self.View;
            if (view == null || view.Root == null) return;
            if (view.Width != Screen.width || view.Height != Screen.height) view.Resize();
            if (view.Loading || view.Failure != null || view.World == null)
            {
                if (view.HudDirty) view.DrawHud();
                return;
            }
            float dt = Mathf.Min(.1f, UnityEngine.Time.unscaledDeltaTime);
            view.ReadInput(dt);
            if (view.PendingSeed >= 0)
            {
                int seed = view.PendingSeed;
                view.PendingSeed = -1;
                view.BuildAsync(seed).Forget();
                return;
            }
            if (!view.Controls.Paused && view.Controls.Dialog == TidalAction.None && view.Zoom > .25f)
            {
                view.Time += dt;
                view.Elapsed += dt;
                if (view.Elapsed >= 1f / 30)
                {
                    view.Elapsed %= 1f / 30;
                    view.MotionDirty = true;
                }
            }
            view.Render();
        }

        private static void Render(this TidalMapView view)
        {
            if (view.CameraDirty || view.MotionDirty || view.HudDirty)
            {
                long start = Stopwatch.GetTimestamp();
                if (view.CameraDirty) view.PrepareWorld();
                if (view.HudDirty) view.DrawHud();
                if (view.MotionDirty) view.Animate();
                view.LastDrawMs = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            }
            view.Tooltip();
        }

        private static async UniTask BuildAsync(this TidalMapView view, int seed)
        {
            if (view.Loading) return;
            view.Loading = true;
            CancellationToken token = view.Token;
            try
            {
                if (view.Root == null) await view.CreateLayersAsync();
                token.ThrowIfCancellationRequested();
                view.DrawHud();
                view.DrawPortrait();
                view.Tooltip();
                // 不跨线程访问实体、GameObject 或资源管理器。构图成功后一次替换整个地图快照。
                TidalConfig config = view.Config;
                TidalWorld next = await UniTask.RunOnThreadPool(() => TidalWorldGenerator.Generate(config, seed, token),
                    cancellationToken: token);
                token.ThrowIfCancellationRequested();
                var watch = Stopwatch.StartNew();
                view.Upload(next);
                view.UploadMs = watch.Elapsed.TotalMilliseconds;
                view.World = next;
                view.Controls.TooltipItem = view.Controls.TooltipZone = -1;
                view.Controls.HoverButton = -1;
                view.Controls.Pressed = view.Controls.Dragging = false;
                view.Controls.Notice = null;
                view.Time = view.Elapsed = 0;
                view.ClearFilter();
                view.Land();
                view.Loading = false;
                view.Render();
                UnityGameFramework.Runtime.Log.Info($"[TidalIsles] seed={seed} islands={next.Islands.Count} items={next.Items.Count} " +
                    $"generate={next.GenerationMs}ms upload={view.UploadMs:F2}ms firstDraw={view.LastDrawMs:F2}ms " +
                    $"visible={view.Visible.Count} motionQuads={view.Motion.Quads} size={view.Width}x{view.Height}");
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception error)
            {
                view.Failure = "绘制失败，请查看 Unity 控制台";
                view.HudDirty = true;
                UnityGameFramework.Runtime.Log.Error($"[TidalIsles] {error}");
            }
            finally
            {
                view.Loading = false;
            }
        }

        private static async UniTask<T> LoadAsync<T>(this TidalMapView view, string path) where T : UnityEngine.Object
        {
            view.Token.ThrowIfCancellationRequested();
            T asset = await GameEntry.Resource.LoadAssetAsync<T>(path);
            if (asset == null) throw new InvalidOperationException($"无法加载 {path}");
            if (view.Token.IsCancellationRequested)
            {
                if (GameEntry.Resource != null) GameEntry.Resource.UnloadAsset(asset);
                view.Token.ThrowIfCancellationRequested();
            }
            view.Assets.Add(asset);
            return asset;
        }

        private static async UniTask CreateLayersAsync(this TidalMapView view)
        {
            TextAsset json = await view.LoadAsync<TextAsset>($"{TexturePath}Atlas.json");
            view.Config = TidalWorldGenerator.Parse(json.text);
            view.Atlas = await view.LoadAsync<Texture2D>($"{TexturePath}Illustrations.png");
            Texture2D grain = await view.LoadAsync<Texture2D>($"{TexturePath}Grain.png");
            Shader shader = await view.LoadAsync<Shader>("Assets/Res/Shader/Map/TidalTerrain.shader");
            view.Font = await view.LoadAsync<TMP_FontAsset>("Assets/Res/Font/MaShanZheng-RegularSDF.asset");
            view.Token.ThrowIfCancellationRequested();
            view.PrepareSprites();
            // 项目字体自带白描边，地图在浅色纸面上使用独立材质，避免改动共享字体资源。
            view.FontMaterial = new Material(view.Font.material) { name = "Tidal Ink", hideFlags = HideFlags.DontSave };
            view.FontMaterial.SetColor("_FaceColor", Color.white);
            view.FontMaterial.SetFloat("_OutlineWidth", 0);
            view.FontMaterial.SetFloat("_FaceDilate", .12f);
            view.TerrainMaterial = new Material(shader) { name = "Tidal Terrain", hideFlags = HideFlags.DontSave };
            view.TerrainMaterial.SetTexture("_Grain", grain);
            var zones = new Vector4[view.Config.Zones.Length];
            for (int i = 0; i < zones.Length; i++)
            {
                int[] rgb = view.Config.Zones[i].Tint;
                zones[i] = new Vector4(rgb[0] / 255f, rgb[1] / 255f, rgb[2] / 255f, 1);
            }
            view.TerrainMaterial.SetVectorArray("_Zones", zones);
            var root = new GameObject("Tidal Isles", typeof(RectTransform));
            view.Root = (RectTransform)root.transform;
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1200;
            view.Background = view.Layer("Ocean", view.Atlas);
            view.Terrain = view.Layer("Terrain", null, view.TerrainMaterial);
            view.Ground = view.Layer("Ground", view.Atlas);
            view.Motion = view.Layer("Sea and wildlife", view.Atlas);
            view.Chart = view.Layer("Chart", null);
            view.Hud = view.Layer("Controls", view.Atlas);
            view.Portrait = view.Layer("Portrait", view.Atlas);
        }

        private static void Upload(this TidalMapView view, TidalWorld world)
        {
            var terrain = new Texture2D(TidalWorld.Columns, TidalWorld.Rows, TextureFormat.RGBA32, false, true)
            {
                name = "Tidal Biomes", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var chart = new Texture2D(TidalWorld.Columns / 4, TidalWorld.Rows / 4, TextureFormat.RGBA32, false)
            {
                name = "Tidal Chart", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            terrain.LoadRawTextureData(world.Terrain);
            chart.LoadRawTextureData(world.Chart);
            terrain.Apply(false, true);
            chart.Apply(false, true);
            world.Terrain = world.Chart = null;
            UnityEngine.Object.Destroy(view.GroundTexture);
            UnityEngine.Object.Destroy(view.ChartTexture);
            view.Terrain.Texture = view.GroundTexture = terrain;
            view.Chart.Texture = view.ChartTexture = chart;
        }

        [EntitySystem]
        private static void Destroy(this TidalMapComponent self)
        {
            self.Lifetime?.Cancel();
            self.Lifetime?.Dispose();
            self.Lifetime = null;
            TidalMapView view = self.View;
            self.View = null;
            if (view == null) return;
        #if UNITY_EDITOR
            if (view.Controls.Maximized != null && view.Controls.Maximized.maximized)
                view.Controls.Maximized.maximized = false;
        #endif
            if (view.Root != null) UnityEngine.Object.Destroy(view.Root.gameObject);
            foreach (TidalLayer layer in view.Layers)
            {
                foreach (Mesh mesh in layer.Meshes) UnityEngine.Object.Destroy(mesh);
            }
            UnityEngine.Object.Destroy(view.FontMaterial);
            UnityEngine.Object.Destroy(view.TerrainMaterial);
            UnityEngine.Object.Destroy(view.GroundTexture);
            UnityEngine.Object.Destroy(view.ChartTexture);
            if (GameEntry.Resource == null) return;
            foreach (UnityEngine.Object asset in view.Assets)
            {
                if (asset != null) GameEntry.Resource.UnloadAsset(asset);
            }
        }
    }
}
