using UnityEngine;
using static ET.Client.TidalKind;

namespace ET.Client
{
    public static class TidalIllustrations
    {
        internal static void Shadow(this TidalMapView view, TidalLayer layer, TidalItem item, float x)
        {
            if (item.Kind == Shoal) return;
            int frame = item.Kind switch
            {
                Palm => item.Flip == 1 ? 2 : 3,
                TidalKind.Tree => 4,
                Mangrove => 5,
                _ => item.Zone < 6 ? 1 : 0
            };
            float size = frame >= 2 ? (float)item.Size : (float)item.Radius / (frame == 0 ? 45 : 42);
            layer.Image(view.Sprites["foot"][frame], x, (float)item.Y, size, size);
        }

        internal static void DrawItem(this TidalMapView view, TidalLayer layer, TidalItem item, float x, float y,
            float scale, int flip, float time)
        {
            TidalKind kind = item.Kind;
            float sx = scale * flip, phase = (float)item.Phase, t = time + phase;
            int variant = item.Variant;
            TidalSprite[] frames = view.Items[(int)kind];
            TidalSprite sprite = frames[variant % frames.Length];
            if (item.Zone < 6 && kind != Shoal)
            {
                float r = view.Config.Species[(int)kind].Radius / 40f;
                layer.Image(view.Sprites["ripple"][(int)(t * 5.6f) % 16], x, y, sx * r, scale * r);
            }
            switch (kind)
            {
                case Crab:
                case Shoal:
                    int frame = (int)(t * (kind == Crab ? 2.1f : 2f) * (16 / (2 * Mathf.PI))) % 16;
                    layer.Image(frames[frame], x, y, sx, scale);
                    return;
                case Jelly:
                    float beat = IslandBioluminescence.BellBeat(item, time);
                    float glow = IslandBioluminescence.BellGlow(beat);
                    if (layer != view.Portrait) glow *= 1 - view.Player.Climate.Daylight();
                    layer.DrawJelly(view.Lights.Wildlife.Art, x, y - scale * IslandBioluminescence.BellLift(beat),
                        sx * .264f, beat, .38f * (1 - Mathf.Cos(beat)), glow);
                    return;
                case Boat:
                case Barrel:
                case Wreck:
                    layer.Image(sprite, x, y + scale * 2.7f * Mathf.Sin(t * 2), sx, scale,
                        flip * (kind == Wreck ? .011f : .038f) * Mathf.Cos(t * 1.8f));
                    return;
            }
            float wind = IslandAtmosphereSystem.PlantWind(item, time);
            switch (kind)
            {
                case Palm:
                    layer.Image(sprite, x, y, sx, scale);
                    if (layer == view.Foreground) view.FadeLeaves(layer, x - 42 * sx, y - 149 * scale, 89 * scale, 54 * scale);
                    layer.Image(view.Sprites["top"][variant], x - 42 * sx, y - 133 * scale,
                        sx, scale * (1 + wind * .48f), wind * flip);
                    break;
                case TidalKind.Tree:
                case Mangrove:
                    layer.Image(sprite, x, y, sx, scale);
                    if (layer == view.Foreground) view.FadeLeaves(layer, x, y - 113 * scale, 71 * scale, 57 * scale);
                    layer.Image(view.Sprites["crown"][variant], x, y - 101 * scale,
                        sx, scale * (1 + wind * .32f), .6f * wind * flip);
                    break;
                case Grass:
                case Sprout:
                case Reed:
                case Berry:
                case Bloom:
                case Bamboo:
                case Kelp:
                    if (kind == Bamboo && layer == view.Foreground)
                        view.FadeLeaves(layer, x, y - 69 * scale, 42 * scale, 63 * scale);
                    layer.Image(sprite, x, y, sx, scale, 0, wind * (kind == Kelp ? 3 : 1.45f));
                    if (kind == Bloom && phase > 3.9f)
                    {
                        layer.Image(view.Sprites["butterfly"][0], x + Mathf.Sin(t) * 27 * sx,
                            y + (-56 + Mathf.Cos(2 * t) * 8) * scale, sx * (.2f + Mathf.Abs(Mathf.Sin(t * 11))),
                            scale, Mathf.Sin(t) * .6f * flip);
                    }
                    break;
                default:
                    layer.Image(sprite, x, y, sx, scale);
                    break;
            }
        }

        private static void FadeLeaves(this TidalMapView view, TidalLayer layer, float cx, float cy, float rx, float ry)
        {
            // 仅在前景叶片盖住人物面部时淡化，树干的遮挡和脚底碰撞不受影响。
            float dx = (view.Player.Position.x - cx) / (rx + 12);
            float dy = (view.Player.Position.y - 63 - cy) / (ry + 13);
            float distance = dx * dx + dy * dy;
            if (distance > 1.38f) return;
            float visibility = Mathf.SmoothStep(.32f, 1, Mathf.InverseLerp(.64f, 1.38f, distance));
            layer.Color.a = (byte)(layer.Color.a * visibility);
        }

        internal static void DrawVisible(this TidalMapView view)
        {
            TidalControls ui = view.Controls;
            // 两个已排序的列表按落脚点归并。人物只占一个独立图集批次，前景放在其上。
            var buildings = view.Controller.VisibleBlocks;
            int cursor = 0;
            var field = view.Lights.Wildlife;
            int nextFly = 0;
            foreach (int index in view.Visible)
            {
                TidalItem item = view.World.Items[index];
                float x = view.Player.Site.Centers[index].x, y = (float)item.Y;
                while (cursor < buildings.Count && IslandCollision.Center(buildings[cursor]).y <= y)
                    view.DrawBlock(buildings[cursor++]);
                TidalLayer layer = view.DepthLayer(y);
                layer.Color = Color.white;
                if (item.Kind == Crab) view.Shadow(layer, item, x);
                bool match = ui.Ecology && ui.Zone == item.Zone && (int)item.Kind == ui.Filter;
                if (ui.Chosen == index || ui.Hovered == index || match)
                {
                    float r = (float)item.Radius;
                    layer.Image(view.Sprites["halo"][0], x, y + 1, (r * 1.12f + 3) / 55, (r * .46f + 2) / 21);
                }
                else if (ui.Ecology)
                {
                    layer.Color = new Color32(255, 255, 255, (byte)(ui.Filter >= 0 ? 112 : 174));
                }
                view.DrawItem(layer, item, x, y, (float)item.Size, item.Flip, view.Time);
                view.SnowOnItem(layer, item, x, y);
                // 萤火虫紧跟栖息植物所在的深度，前景树冠、人物和房屋仍能遮住它。
                while (nextFly < field.Flies.Count && field.Flies[nextFly].Plant <= index)
                {
                    var fly = field.Flies[nextFly++];
                    if (fly.Plant != index) continue;
                    layer.Color = new Color32(255, 255, 255, (byte)(255 * Mathf.Min(1, fly.Intensity * 5)));
                    layer.DrawFirefly(field.Art, fly.Position.x, fly.Position.y, fly.Scale, fly.Beat, fly.Intensity);
                }
            }
            while (cursor < buildings.Count) view.DrawBlock(buildings[cursor++]);
        }

        internal static void DrawPortrait(this TidalMapView view)
        {
            TidalLayer layer = view.Portrait;
            TidalControls ui = view.Controls;
            layer.Begin(view.UiScale);
            if (ui.Chosen >= 0 && !ui.Hidden && ui.Dialog == TidalAction.None && !view.Loading)
            {
                TidalItem item = view.World.Items[ui.Chosen];
                TidalSpecies species = view.Config.Species[(int)item.Kind];
                Rect rect = ui.Portrait;
                float scale = Mathf.Min(rect.height * .74f / species.Height, rect.width * .39f / species.Width);
                scale = Mathf.Min(scale, 3.6f);
                view.DrawItem(layer, item, rect.center.x + (item.Kind == Palm ? 36 : 0),
                    rect.center.y + species.Height * scale * .39f, scale, 1, view.Time);
            }
            layer.End();
        }
    }
}
