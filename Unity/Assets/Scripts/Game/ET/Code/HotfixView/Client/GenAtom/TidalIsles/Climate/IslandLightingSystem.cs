using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace ET.Client
{
    public static class IslandLightingSystem
    {
        internal static void CreateLights(this TidalMapView v, Shader source, Shader composite)
        {
            var map = v.Lights;
            map.Source = new Material(source) { name = "Tidal Light Sources", hideFlags = HideFlags.DontSave };
            map.Mesh = new Mesh { name = "Tidal Light Fans", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            map.Mesh.MarkDynamic();
            map.Wildlife.Mesh = new Mesh { name = "Tidal Bioluminescence", hideFlags = HideFlags.DontSave };
            map.Wildlife.Mesh.MarkDynamic();
            map.Wildlife.Art = v.GlowArt(false);
            v.Studio.Glow = v.GlowArt(true);
            map.Commands = new CommandBuffer { name = "Tidal local lights" };
            for (int i = 0; i < map.Directions.Length; i++)
            {
                math.sincos(2 * math.PI * i / map.Directions.Length, out float s, out float c);
                map.Directions[i] = new float2(c, s);
            }
            v.Lighting = v.Layer("World lighting", Texture2D.blackTexture,
                new Material(composite) { name = "Tidal Lighting", hideFlags = HideFlags.DontSave });
        }

        internal static void ReleaseLights(this TidalMapView v)
        {
            var map = v.Lights;
            map.Commands?.Release();
            UnityEngine.Object.Destroy(map.Mask);
            UnityEngine.Object.Destroy(map.Mesh);
            UnityEngine.Object.Destroy(map.Wildlife.Mesh);
            UnityEngine.Object.Destroy(map.Source);
            UnityEngine.Object.Destroy(v.Lighting?.Material);
        }

        private const float Height = IslandLightMap.Height;

        private static void Vertex(IslandLightMap map, float2 point, float2 offset, Color32 color, float phase, float edge = 0)
        {
            map.Vertices.Add(new Vector3(point.x, point.y, phase));
            map.Coordinates.Add(new Vector3(offset.x, offset.y, edge));
            map.Colors.Add(color);
        }

        private static void AddSource(this IslandLightMap map, float2 origin, float radius, float phase)
        {
            if (radius <= 0 || math.any(math.abs(origin - map.Viewport.xy) > map.Viewport.zw + radius)) return;
            var data = new float4(origin, radius, phase);
            int index = map.Sources++;
            if (index == map.Emitters.Count) map.Emitters.Add(data);
            else if (math.any(map.Emitters[index] != data))
            {
                map.Emitters[index] = data;
                map.Dirty = true;
            }
        }

        private static void AppendFan(this IslandLightMap map, IslandSite site, float4 source, Color32 color, bool wildlife)
        {
            float2 origin = source.xy;
            float radius = source.z;
            int first = map.Vertices.Count;
            float2 scale = .5f / map.Viewport.zw;
            float2 center = .5f + (origin - map.Viewport.xy) * scale;
            Vertex(map, center, default, color, source.w);
            int stride = wildlife ? 16 : site.Pieces.Count == 0 ? 8 : 1;
            for (int i = 0; i < map.Directions.Length; i += stride)
            {
                float2 dir = map.Directions[i];
                float distance = site.CastLight(origin, dir, radius, wildlife ? 0 : IslandSite.Size);
                float2 delta = distance * dir;
                Vertex(map, center + delta * scale, delta / radius, color, source.w, 1);
                int here = map.Vertices.Count - 1;
                map.Triangles.Add(first);
                map.Triangles.Add(here);
                map.Triangles.Add(i + stride < map.Directions.Length ? here + 1 : first + 1);
            }
        }

        private static void ClearFans(this IslandLightMap map)
        {
            map.Vertices.Clear();
            map.Coordinates.Clear();
            map.Colors.Clear();
            map.Triangles.Clear();
        }

        private static void UploadFans(this IslandLightMap map, Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(map.Vertices);
            mesh.SetUVs(0, map.Coordinates);
            mesh.SetColors(map.Colors);
            mesh.SetTriangles(map.Triangles, 0, false);
        }

        private static void Rebuild(this IslandLightMap map, IslandSite site)
        {
            map.Revision = site.Revision;
            map.CachedSources = map.Sources;
            map.MeshUpdates++;
            map.ClearFans();
            for (int i = 0; i < map.Sources; i++)
            {
                var source = map.Emitters[i];
                var color = source.w < 0 ? new Color32(255, 200, 124, 255) : new Color32(255, 128, 49, 255);
                map.AppendFan(site, source, color, false);
            }
            map.UploadFans(map.Mesh);
        }

        private static void GlowFans(this IslandLightMap map, IslandSite site)
        {
            // 微光共用光照纹理与顶点暂存区。独立的动态网格不会使固定篝火的遮挡缓存失效。
            var field = map.Wildlife;
            var lift = new float2(0, Height);
            map.ClearFans();
            foreach (var jelly in field.Jellies)
                map.AppendFan(site, new float4(jelly.xy + lift, jelly.z, -2),
                    new Color32(31, 194, 255, (byte)(255 * jelly.w)), true);
            foreach (var fly in field.Flies)
                map.AppendFan(site, new float4(fly.Position + lift, 20 + 16 * fly.Intensity, -2),
                    new Color32(168, 245, 38, (byte)(255 * fly.Intensity)), true);
            map.UploadFans(field.Mesh);
            field.MeshUpdates++;
        }

        private static void DrawSources(this TidalMapView v)
        {
            var map = v.Lights;
            var p = v.Player;
            // 光源和墙体用脚底坐标求遮挡，再将光场抬高至插画的灯芯高度。
            var viewport = new float4(v.X, v.Y + Height, v.HalfWidth, v.HalfHeight);
            map.Dirty = map.Revision != p.Site.Revision || math.any(map.Viewport != viewport);
            map.Viewport = viewport;
            DRIslandItem hand = IslandSurvival.Gear(p.Worn.Hand);
            if (hand.HandRange() > 0) map.AddSource(p.Position, hand.HandRange(), hand.Id == "lamp" ? -1 : 0);
            foreach (var pair in p.Site.Fires)
            {
                if (!pair.Value.Burning) continue;
                map.AddSource(IslandCollision.Center(pair.Key), pair.Value.Radius(), (pair.Key % 97) * .37f);
            }
            bool glow = map.Wildlife.Jellies.Count + map.Wildlife.Flies.Count > 0;
            if (map.Sources == 0) map.Revision = -1;
            // 火焰闪动由顶点着色器处理。视口、光源和障碍不变时不重复投射射线或上传网格。
            else if (map.Dirty || map.Sources != map.CachedSources) map.Rebuild(p.Site);
            if (glow) map.GlowFans(p.Site);
            else if (map.Sources == 0) return;

            // 全部可见光源共用一张降采样纹理，无光时无离屏绘制。
            float ratio = math.min(.5f, 960f / math.max(v.Width, v.Height));
            int width = math.max(1, (int)(v.Width * ratio)), height = math.max(1, (int)(v.Height * ratio));
            if (map.Mask == null || map.Mask.width != width || map.Mask.height != height)
            {
                UnityEngine.Object.Destroy(map.Mask);
                map.Mask = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "Tidal Light Map", hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
            }
            if (!map.Mask.IsCreated()) map.Mask.Create();
            map.Source.SetFloat("_Clock", v.Time);
            CommandBuffer commands = map.Commands;
            commands.Clear();
            commands.SetRenderTarget(map.Mask);
            commands.ClearRenderTarget(false, true, Color.black);
            if (map.Sources > 0) commands.DrawMesh(map.Mesh, Matrix4x4.identity, map.Source, 0, 0);
            if (glow) commands.DrawMesh(map.Wildlife.Mesh, Matrix4x4.identity, map.Source, 0, 0);
            Graphics.ExecuteCommandBuffer(commands);
            v.Lighting.Texture = map.Mask;
        }

        internal static bool Illuminated(this TidalMapView v, Vector2 world)
        {
            return v.Player.Climate.Phase != IslandPhase.Night || LitPoint(v.Player, new float2(world.x, world.y + Height));
        }

        internal static bool LitDoor(this TidalMapView v, int key)
        {
            var site = v.Player.Site;
            if (key < 0 || !site.Blocks[key].Door()) return false;
            float2 at = IslandCollision.Center(key);
            float2 shift = (site.SideDoor(key) ? new float2(1, 0) : new float2(0, 1)) * (IslandSite.Half + .5f);
            return LitPoint(v.Player, at - shift) || LitPoint(v.Player, at + shift);
        }

        internal static bool LitPoint(IslandSurvivor p, float2 point)
        {
            float radius = IslandSurvival.Gear(p.Worn.Hand).HandRange();
            return p.Site.Reaches(p.Position, point, radius) || p.Site.Firelit(point);
        }

        internal static void DrawLighting(this TidalMapView v)
        {
            TidalLayer layer = v.Lighting;
            layer.Begin();
            v.Lights.Sources = 0;
            layer.Texture = Texture2D.blackTexture;
            IslandClimate c = v.Player.Climate;
            float day = c.Daylight();
            v.GatherGlow(day);
            if (day < 1) v.DrawSources();
            v.Lights.Blackout = day == 0 && v.Lights.Sources == 0 &&
                v.Lights.Wildlife.Jellies.Count == 0 && v.Lights.Wildlife.Flies.Count == 0;
            if (day < 1 || c.Clouds > .005f)
            {
                float dusk = math.sin(math.PI * day) * (c.Phase == IslandPhase.Dusk ? 1 : .45f);
                float value = day * day * (1 - .28f * c.Clouds);
                layer.Material.SetVector("_Sun", new Vector4(value * (1 + .36f * dusk),
                    value * (1 - .2f * dusk), value * (1 - .47f * dusk), 1 - day * day));
                layer.Tile(new Rect(0, 0, v.Width, v.Height), new Vector4(0, 0, 1, 1));
            }
            layer.End();
        }
    }
}
