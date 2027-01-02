using System;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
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
        #if UNITY_EDITOR
            view.Studio.OpenOnLoad = UnityEditor.SessionState.GetBool(TidalMapComponent.StudioRequest, false);
            UnityEditor.SessionState.EraseBool(TidalMapComponent.StudioRequest);
        #endif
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
            view.ReadMovement();
            if (view.PendingSeed >= 0)
            {
                int seed = view.PendingSeed;
                view.PendingSeed = -1;
                view.BuildAsync(seed).Forget();
                return;
            }
            if (view.InStudio()) view.TickStudio(dt);
            else if (!view.Controller.Building) view.TickSurvivor(dt);
            if (!view.Controller.Building && !view.Controls.Paused && view.Controls.Dialog == TidalAction.None && view.Zoom > .25f)
            {
                view.Time += dt;
                view.Elapsed += dt;
                if (view.Elapsed >= 1f / 30)
                {
                    view.Elapsed %= 1f / 30;
                    view.Player.UpdateCrabs(view.Time);
                    view.MotionDirty = true;
                }
            }
            view.RefreshContext();
            view.Render();
        }

        private static void Render(this TidalMapView view)
        {
            if (view.CameraDirty || view.MotionDirty || view.HudDirty || view.ActorDirty)
            {
                long start = Stopwatch.GetTimestamp();
                bool wasBlack = view.Lights.Blackout;
                view.DrawLighting();
                if (wasBlack != view.Lights.Blackout) view.CameraDirty = true;
                view.ApplyClimate();
                if (view.CameraDirty) view.MotionDirty = true;
                if (view.CameraDirty) view.PrepareWorld();
                if (view.HudDirty) view.DrawHud();
                if (view.MotionDirty) view.Animate();
                if (!view.InStudio() || view.Actor.Quads != 0) view.DrawActor();
                view.DrawWeather();
                if (view.InStudio() || view.Stage.Quads != 0) view.DrawStage();
                view.ActorDirty = false;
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
                view.ResetSurvivor(view.Player?.Hero ?? Tables.Instance.DTIslandHero.DataList[0]);
                if (view.Studio.OpenOnLoad)
                {
                    view.Studio.OpenOnLoad = false;
                    view.OpenStudio(true);
                }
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
            TextAsset sheet = await view.LoadAsync<TextAsset>($"{TexturePath}Cast.json");
            Texture2D cast = await view.LoadAsync<Texture2D>($"{TexturePath}Cast.png");
            view.Studio.Bind(cast, sheet.text);
            Texture2D grain = await view.LoadAsync<Texture2D>($"{TexturePath}Grain.png");
            Shader shader = await view.LoadAsync<Shader>("Assets/Res/Shader/Map/TidalTerrain.shader");
            Shader sourceShader = await view.LoadAsync<Shader>("Assets/Res/Shader/Map/TidalLightSource.shader");
            Shader lightingShader = await view.LoadAsync<Shader>("Assets/Res/Shader/Map/TidalLighting.shader");
            TMP_FontAsset source = await view.LoadAsync<TMP_FontAsset>("Assets/Res/Font/MaShanZheng-RegularSDF.asset");
            view.Token.ThrowIfCancellationRequested();
            view.PrepareSprites();
            // 登录页与地图的生命周期不同。用项目字体源创建本局独立的 SDF 图集，
            // 避免禁用 Domain Reload 时引用上一次 Play 已释放的动态字形纹理。
            if (source.sourceFontFile == null) throw new InvalidOperationException("海岛字体缺少动态字体源");
            view.Font = TMP_FontAsset.CreateFontAsset(source.sourceFontFile, 48, 5, GlyphRenderMode.SDFAA,
                2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (view.Font == null) throw new InvalidOperationException("无法创建海岛界面字体");
            view.Font.name = "Tidal Isles";
            view.Font.hideFlags = view.Font.material.hideFlags = view.Font.atlasTextures[0].hideFlags = HideFlags.DontSave;
            view.Font.material.SetFloat("_FaceDilate", .12f);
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
            view.Actor = view.Layer("Survivor", cast);
            view.Foreground = view.Layer("Foreground", view.Atlas);
            view.Weather = view.Layer("Precipitation", view.Atlas);
            view.CreateLights(sourceShader, lightingShader);
            view.Blueprint = view.Layer("Building plan", view.Atlas);
            view.Chart = view.Layer("Chart", null);
            view.Hud = view.Layer("Controls", view.Atlas);
            view.Props = view.Layer("Inventory", cast);
            view.Stage = view.Layer("Animation preview", cast);
            view.Portrait = view.Layer("Portrait", view.Atlas);
            view.Joystick = view.Layer("Movement", cast);
            Vector4 pixel = view.Studio.Art["white"].UV;
            float u = (pixel.x + pixel.z) / 2, v = (pixel.y + pixel.w) / 2;
            var white = new TidalSprite { UV = new Vector4(u, v, u, v) };
            view.Props.White = view.Stage.White = view.Actor.White = view.Joystick.White = white;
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
            // TMP_FontAsset.OnDestroy 同时释放本局的动态材质与字形图集。
            UnityEngine.Object.Destroy(view.Font);
            UnityEngine.Object.Destroy(view.TerrainMaterial);
            view.ReleaseLights();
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
