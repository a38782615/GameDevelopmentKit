using Unity.Mathematics;
using UnityEngine;
using static ET.Client.TidalKind;
using static ET.Client.TidalSampling;

namespace ET.Client
{
    public static class TidalSeaRenderer
    {
        internal static void DrawSea(this TidalMapView view)
        {
            TidalLayer layer = view.Motion;
            float time = view.Time;
            TidalSprite[] glints = view.Sprites["glint"];
            foreach (int index in view.Glints)
            {
                TidalSample s = view.World.Glints[index];
                float f = .5f + .5f * Mathf.Sin(time * 1.6f + s.Phase + s.Y * .03f);
                if (f < .18f) continue;
                layer.Color = new Color32(255, 255, 255, (byte)(71 + 158 * f));
                layer.Image(glints[s.Phase > 4.9f ? 1 : 0], s.X + Mathf.Sin(time + s.Phase) * 6,
                    s.Y + Mathf.Sin(time * .7f + s.Phase) * 3, s.Size * f, s.Size);
            }
            short[] levels = view.World.Level;
            TidalSprite swell = view.Sprites["swell"][0];
            foreach (int index in view.Swells)
            {
                TidalSample s = view.World.Swells[index];
                float f = (time * .121f + s.Phase) % 1;
                float x = s.X + (f - .5f) * 208, y = s.Y + Mathf.Sin(f * 2 * Mathf.PI) * 11;
                int depth = -Mathf.Max(levels[Index(x, y)],
                    Mathf.Max(levels[Index(x - 65 * s.Size, y)], levels[Index(x + 65 * s.Size, y)]));
                if (depth < 45) continue;
                float amp = Mathf.Sin(f * Mathf.PI);
                layer.Color = new Color32(255, 255, 255, (byte)(amp * Mathf.Clamp01((depth - 45) / 67f) * 255));
                layer.Image(swell, x, y, s.Size, s.Size * (.25f + .75f * amp), -.1f + Mathf.Sin(s.Phase) * .22f);
            }
            foreach (int index in view.Waves)
            {
                TidalBreaker wave = view.World.Breakers[index];
                view.Foam(wave, 0);
                view.Foam(wave, .5f);
            }
        }

        private static void Foam(this TidalMapView view, TidalBreaker wave, float shift)
        {
            TidalLayer layer = view.Motion;
            float time = view.Time;
            float k = (time * .158f + wave.Phase / (2 * Mathf.PI) + shift) % 1;
            float strength = Mathf.Sin(Mathf.PI * k), distance = (1 - k) * (71 + wave.Offset) + 1;
            int last = wave.Points.Length - 1;
            float2 prev = default, start = default;
            int valid = 0;
            // 远景不提交亚像素泡沫颗粒，沿岸主线按投影长度降采样。
            int stride = view.Zoom < .4f ? 3 : view.Zoom < .65f ? 2 : 1;
            for (int sample = 0; sample < last + stride; sample += stride)
            {
                int i = Mathf.Min(sample, last);
                float4 p = wave.Points[i];
                float f = (float)i / last;
                float u = distance + 2.6f * Mathf.Sin(wave.Phase + f * 13 + time) + Mathf.Sin(f * 25 - time * 2);
                float2 point = p.xy + p.zw * u;
                if (view.World.Level[Index(point.x, point.y)] >= 0)
                {
                    valid = 0;
                    continue;
                }
                float2 end = (point + prev) * .5f;
                float alpha = Mathf.Sin(Mathf.PI * f) * strength;
                if (valid >= 2 && alpha > .055f && view.World.Level[Index(end.x, end.y)] < 0)
                {
                    float w = (1.6f + 4.8f * alpha) * (.86f + .24f * Mathf.Sin(19 * f + wave.Phase + time));
                    layer.Line(start.x, start.y, end.x, end.y, w, new Color32(255, 246, 193, (byte)Mathf.Min(250, 370 * alpha)));
                    if (stride == 1 && Mathf.Sin(i * .61f + wave.Phase) > .31f)
                    {
                        float2 offset = p.zw * 8;
                        layer.Line(start.x + offset.x, start.y + offset.y, end.x + offset.x, end.y + offset.y,
                            1.3f, new Color32(250, 246, 195, (byte)(alpha * 135)));
                        layer.Fill(point.x + p.z * 13, point.y + p.w * 14, 3, 2.6f, new Color32(255, 255, 209, (byte)(alpha * 173)));
                    }
                }
                valid++;
                start = end;
                prev = point;
            }
        }

        internal static void DrawDistant(this TidalMapView view)
        {
            TidalLayer layer = view.Ground;
            TidalControls ui = view.Controls;
            if (!ui.Ecology)
            {
                foreach (int index in view.Visible)
                {
                    TidalItem item = view.World.Items[index];
                    if (item.Kind is Palm or TidalKind.Tree or Bamboo or Rock or Ore or Mangrove or Reef or Wreck or Boat or Pool)
                        view.DrawItem(layer, item, (float)item.X, (float)item.Y, (float)item.Size, item.Flip, 0);
                }
            }
            float unit = 1 / view.Scale();
            foreach (int index in view.Waves)
            {
                float4[] points = view.World.Breakers[index].Points;
                float2 prev = points[0].xy + points[0].zw * 36;
                for (int j = 1; j < points.Length; j++)
                {
                    float2 p = points[j].xy + points[j].zw * 36;
                    layer.Line(prev.x, prev.y, p.x, p.y, .8f * unit, new Color32(255, 250, 197, 138));
                    prev = p;
                }
            }
            layer.Color = Color.white;
            TidalSprite dot = view.Sprites["dot"][0];
            if (ui.Filter >= 0)
            {
                foreach (int index in ui.Matches)
                {
                    TidalItem item = view.World.Items[index];
                    layer.Image(dot, (float)item.X, (float)item.Y, .36f * unit, .36f * unit);
                }
            }
            else if (view.Overview())
            {
                layer.Image(dot, (float)view.World.Home.x, (float)view.World.Home.y, .68f * unit, .68f * unit);
            }
        }
    }
}
