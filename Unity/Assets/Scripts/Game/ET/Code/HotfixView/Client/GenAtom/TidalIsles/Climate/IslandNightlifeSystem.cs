using Unity.Mathematics;
using UnityEngine;
using static ET.Client.IslandBioluminescence;

namespace ET.Client
{
    public static class IslandNightlifeSystem
    {
        internal static IslandGlowArt GlowArt(this TidalMapView view, bool studio)
        {
            TidalSprite Part(string key) => studio ? view.Studio.Art[key] : view.Sprites["climate-" + key][0];
            var art = new IslandGlowArt
            {
                Aura = Part("aura"), Body = Part("firefly"), Wing = Part("fly-wing"),
                Bell = Part("bell"), Tendril = Part("tendril")
            };
            // 图集以中心为原点。翅根、触手顶端分别作为局部旋转支点。
            art.Wing.Left -= 28;
            art.Wing.Top -= 25;
            art.Tendril.Top += 44;
            return art;
        }

        // 灯光先于地表裁剪。即使上一帧完全黑暗，也能从独立的栖息点索引发现新的微光。
        internal static void GatherGlow(this TidalMapView v, float day)
        {
            var field = v.Lights.Wildlife;
            field.Flies.Clear();
            field.Jellies.Clear();
            if (day >= 1 || v.Zoom <= .25f) return;
            var p = v.Player;
            var site = p.Site;
            float2 center = new float2(v.X, v.Y), half = new float2(v.HalfWidth, v.HalfHeight);
            foreach (int index in site.Jellies)
            {
                float2 point = site.Centers[index];
                if (point.y < center.y - half.y - 115) continue;
                if (point.y > center.y + half.y + 115) break;
                if (math.abs(point.x - center.x) > half.x + 115 || !p.Habitat(index)) continue;
                TidalItem item = v.World.Items[index];
                float beat = BellBeat(item, v.Time), size = (float)item.Size;
                point.y -= BellLift(beat) * size;
                float light = BellGlow(beat);
                float radius = (58 + 18 * light) * size;
                if (math.any(math.abs(point - center) > half + radius)) continue;
                field.Jellies.Add(new float4(point, radius, light));
            }

            float activity = p.Climate.FireflyActivity();
            if (activity < .004f) return;
            // 缩远后按稳定的植株序号稀疏采样，平移时不重新抽签。
            int step = v.Zoom < .45f ? 8 : v.Zoom < .7f ? 3 : 1;
            for (int i = 0; i < site.FireflyPlants.Count; i += step)
            {
                int index = site.FireflyPlants[i];
                float2 point = site.Centers[index];
                if (point.y < center.y - half.y - 100) continue;
                if (point.y > center.y + half.y + 100) break;
                if (math.abs(point.x - center.x) > half.x + 95 || !p.Habitat(index)) continue;
                int count = GroupSize(v.World.Items[index]);
                for (int member = 0; member < count; member++)
                {
                    if (!site.Flight(index, member, v.Time, activity, out var fly)) continue;
                    fly.Position.y -= IslandLightMap.Height;
                    if (math.any(math.abs(fly.Position - center) > half + 36)) continue;
                    field.Flies.Add(fly);
                    if (field.Flies.Count == IslandNightlife.MaxFlies) return;
                }
            }
        }

        internal static void DrawFirefly(this TidalLayer layer, in IslandGlowArt art, float x, float y,
            float sx, float beat, float intensity, bool rest = false)
        {
            Color32 original = layer.Color;
            float scale = math.abs(sx);
            float width = scale * (2.8f + 2.1f * intensity);
            // 坐标在发光腹部。改变飞行方向只翻转身体，光斑与发光的尾端不会脱节。
            layer.Color = new Color32(184, 249, 53, (byte)(original.a * intensity * .83f));
            layer.Image(art.Aura, x, y, width, width);
            float bx = x + sx * 29, by = y - 15 * scale;
            float open = rest ? .13f : .78f + .48f * beat;
            float sign = math.sign(sx);
            layer.Color = original;
            layer.Image(art.Wing, bx, by, -.72f * sx, open * scale, -sign * .20f);
            layer.Image(art.Body, bx, by, sx, scale);
            layer.Image(art.Wing, bx, by, sx, open * scale, sign * (rest ? -1.02f : .15f * beat));
            layer.Color = new Color32(247, 255, 120, (byte)(original.a * intensity));
            layer.Image(art.Aura, x, y, 1.9f * scale, 1.9f * scale);
            layer.Color = new Color32(255, 255, 212, (byte)(original.a * math.sqrt(intensity)));
            layer.Image(art.Aura, x, y, scale, scale);
            layer.Color = original;
        }

        internal static void DrawJelly(this TidalLayer layer, in IslandGlowArt art, float x, float y,
            float sx, float beat, float pulse, float glow, bool rest = false)
        {
            Color32 original = layer.Color;
            float scale = math.abs(sx), sign = math.sign(sx);
            float spread = 1 - .26f * pulse;
            float radius = (2.6f + glow * 1.6f) * scale;
            if (glow > 0)
            {
                layer.Color = new Color32(47, 235, 251, (byte)(original.a * glow * .73f));
                layer.Image(art.Aura, x, y, radius, radius);
                layer.Color = new Color32(114, 255, 218, (byte)(original.a * glow * .68f));
                layer.Image(art.Aura, x, y + 34 * scale, radius * .97f, radius * .18f);
            }
            layer.Color = original;
            for (int i = -2; i <= 2; i++)
            {
                float drift = math.sin(beat + i * .72f) * (rest ? .07f : .26f) - i * .085f;
                float length = (rest ? .55f : 1 - .38f * pulse) * (1 - math.abs(i) * .11f);
                layer.Image(art.Tendril, x + i * 17 * spread * sx, y + 21 * scale, sx * .87f, scale * length, sign * drift);
            }
            layer.Image(art.Bell, x, y, sx * spread, scale * (1 + .15f * pulse), sign * .054f * math.sin(beat));
            if (glow <= 0) return;
            layer.Color = new Color32(157, 255, 239, (byte)(original.a * .74f * glow));
            layer.Image(art.Aura, x, y + 24 * scale, scale * 1.54f, scale * .57f);
            layer.Color = original;
        }
    }
}
