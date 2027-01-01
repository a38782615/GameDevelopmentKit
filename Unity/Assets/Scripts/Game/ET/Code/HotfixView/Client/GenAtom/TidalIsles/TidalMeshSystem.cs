using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    public static class TidalMeshSystem
    {
        // CanvasRenderer 使用 16 位索引。一个分页最多 60,000 个顶点，跨页复用同一组写入缓冲。
        private const int MaxVertices = 60000;

        internal static RectTransform Rect(string name, Transform parent)
        {
            var transform = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            transform.SetParent(parent, false);
            transform.anchorMin = Vector2.zero;
            transform.anchorMax = Vector2.one;
            transform.pivot = Vector2.up;
            transform.offsetMin = Vector2.zero;
            transform.offsetMax = Vector2.zero;
            return transform;
        }

        internal static TidalLayer Layer(this TidalMapView view, string name, Texture texture, Material material = null)
        {
            var layer = new TidalLayer
            {
                Root = Rect(name, view.Root), Texture = texture, Material = material ?? Graphic.defaultGraphicMaterial,
                White = view.Sprites["white"][0]
            };
            // 固色几何始终采白色块中央，避免双线性采样吃到透明边缘。
            Vector4 uv = layer.White.UV;
            layer.White.UV = new Vector4((uv.x + uv.z) / 2, (uv.y + uv.w) / 2, (uv.x + uv.z) / 2, (uv.y + uv.w) / 2);
            view.Layers.Add(layer);
            return layer;
        }

        internal static void PrepareSprites(this TidalMapView view)
        {
            float w = view.Atlas.width, h = view.Atlas.height;
            foreach (TidalFrame frame in view.Config.Frames)
            {
                if (!view.Sprites.TryGetValue(frame.Id, out TidalSprite[] frames) || frame.Frame >= frames.Length)
                {
                    Array.Resize(ref frames, frame.Frame + 1);
                    view.Sprites[frame.Id] = frames;
                }
                frames[frame.Frame] = new TidalSprite
                {
                    UV = new Vector4(frame.X / w, 1 - frame.Y / h, (frame.X + frame.W) / w, 1 - (frame.Y + frame.H) / h),
                    Left = frame.Left, Top = frame.Top, Width = frame.W / frame.Scale, Height = frame.H / frame.Scale
                };
            }
            view.Items = new TidalSprite[view.Config.Species.Length][];
            for (int i = 0; i < view.Items.Length; i++)
            {
                view.Items[i] = view.Sprites[i == (int)TidalKind.Palm ? "trunk" : view.Config.Species[i].Id];
            }
        }

        internal static void Begin(this TidalLayer layer, float scale = 1, float x = 0, float y = 0)
        {
            layer.Pages = layer.Quads = 0;
            layer.Scale = scale;
            layer.X = x;
            layer.Y = y;
            layer.Color = Color.white;
        }

        internal static void End(this TidalLayer layer)
        {
            if (layer.Vertices.Count > 0) layer.Flush();
            for (int i = layer.Pages; i < layer.Renderers.Count; i++) layer.Renderers[i].Clear();
        }

        private static void Flush(this TidalLayer layer)
        {
            int page = layer.Pages++;
            if (page == layer.Meshes.Count)
            {
                var mesh = new Mesh { name = $"Tidal {layer.Root.name} {page}", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                layer.Meshes.Add(mesh);
                layer.Renderers.Add(Rect(mesh.name, layer.Root).gameObject.AddComponent<CanvasRenderer>());
            }
            Mesh target = layer.Meshes[page];
            int count = layer.Vertices.Count;
            for (int i = layer.Indices.Count / 6 * 4; i < count; i += 4)
            {
                layer.Indices.Add(i);
                layer.Indices.Add(i + 1);
                layer.Indices.Add(i + 2);
                layer.Indices.Add(i);
                layer.Indices.Add(i + 2);
                layer.Indices.Add(i + 3);
            }
            target.Clear();
            target.SetVertices(layer.Vertices);
            target.SetUVs(0, layer.UV);
            target.SetColors(layer.Colors);
            target.SetTriangles(layer.Indices, 0, count / 4 * 6, 0, true);
            CanvasRenderer renderer = layer.Renderers[page];
            renderer.SetMaterial(layer.Material, layer.Texture);
            renderer.SetMesh(target);
            layer.Vertices.Clear();
            layer.UV.Clear();
            layer.Colors.Clear();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Quad(this TidalLayer layer, float x, float y, float dx, float dy, float ex, float ey, Vector4 uv)
        {
            if (layer.Vertices.Count >= MaxVertices) layer.Flush();
            layer.Quads++;
            float s = layer.Scale;
            x = layer.X + s * x;
            y = -layer.Y - s * y;
            dx *= s;
            dy *= -s;
            ex *= s;
            ey *= -s;
            layer.Vertices.Add(new Vector3(x, y));
            layer.Vertices.Add(new Vector3(x + dx, y + dy));
            layer.Vertices.Add(new Vector3(x + dx + ex, y + dy + ey));
            layer.Vertices.Add(new Vector3(x + ex, y + ey));
            layer.UV.Add(new Vector2(uv.x, uv.y));
            layer.UV.Add(new Vector2(uv.z, uv.y));
            layer.UV.Add(new Vector2(uv.z, uv.w));
            layer.UV.Add(new Vector2(uv.x, uv.w));
            Color32 color = layer.Color;
            layer.Colors.Add(color);
            layer.Colors.Add(color);
            layer.Colors.Add(color);
            layer.Colors.Add(color);
        }

        internal static void Image(this TidalLayer layer, TidalSprite sprite, float x, float y, float sx = 1,
            float sy = 1, float angle = 0, float shear = 0)
        {
            float c = angle == 0 ? 1 : Mathf.Cos(angle);
            float s = angle == 0 ? 0 : Mathf.Sin(angle);
            float a = c * sx, b = s * sx, d = shear * sx - s * sy, e = c * sy;
            layer.Quad(x + a * sprite.Left + d * sprite.Top, y + b * sprite.Left + e * sprite.Top,
                a * sprite.Width, b * sprite.Width, d * sprite.Height, e * sprite.Height, sprite.UV);
        }

        internal static void Fill(this TidalLayer layer, float x, float y, float w, float h, Color32 color)
        {
            layer.Color = color;
            layer.Quad(x, y, w, 0, 0, h, layer.White.UV);
        }

        internal static void Tile(this TidalLayer layer, Rect rect, Vector4 uv)
        {
            layer.Color = Color.white;
            layer.Quad(rect.x, rect.y, rect.width, 0, 0, rect.height, uv);
        }

        internal static void Line(this TidalLayer layer, float x, float y, float x2, float y2, float width, Color32 color)
        {
            float dx = x2 - x, dy = y2 - y;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length < .001f) return;
            float f = width * .5f / length;
            float a = -dy * f, b = dx * f;
            layer.Color = color;
            layer.Quad(x - a - dx * .04f, y - b - dy * .04f, dx * 1.08f, dy * 1.08f, 2 * a, 2 * b, layer.White.UV);
        }

        internal static void Border(this TidalLayer layer, Rect rect, float d, Color32 color)
        {
            layer.Fill(rect.x, rect.y, rect.width, d, color);
            layer.Fill(rect.x, rect.yMax - d, rect.width, d, color);
            layer.Fill(rect.x, rect.y + d, d, rect.height - d * 2, color);
            layer.Fill(rect.xMax - d, rect.y + d, d, rect.height - d * 2, color);
        }
    }
}
