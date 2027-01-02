using UnityEngine;
using static ET.Client.TidalHudGraphics;

namespace ET.Client
{
    public static class IslandLightingSystem
    {
        internal static void DrawLighting(this TidalMapView v)
        {
            TidalLayer layer = v.Lighting;
            float scale = v.Scale();
            layer.Begin(scale, v.Width * .5f - v.X * scale, v.Height * .5f - v.Y * scale);
            if (v.Loading || v.Player == null || v.Zoom <= .25f || v.InStudio() || v.Controls.Ecology)
            {
                layer.End();
                return;
            }
            IslandClimate c = v.Player.Climate;
            float t = c.DayProgress;
            float dusk = c.DuskStart, night = c.NightStart;
            float sunset = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(dusk - .025f, night, t));
            float dawn = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.955f, 1, t));
            float darkness = Mathf.Min(sunset, dawn);
            float warmth = t < night ? Mathf.Sin(Mathf.InverseLerp(dusk, night, t) * Mathf.PI) : 0;
            var bounds = new Rect(v.X - v.HalfWidth, v.Y - v.HalfHeight, v.HalfWidth * 2, v.HalfHeight * 2);
            if (c.Clouds > .01f)
                layer.Fill(bounds.x, bounds.y, bounds.width, bounds.height, Tint(0x536572, (byte)(c.Clouds * 49)));
            if (warmth > .001f)
                layer.Fill(bounds.x, bounds.y, bounds.width, bounds.height, Tint(0xb85c35, (byte)(warmth * 61)));
            if (darkness > .001f)
            {
                layer.Fill(bounds.x, bounds.y, bounds.width, bounds.height, Tint(0x101b3d, (byte)(darkness * 179)));
                float moon = .06f + .02f * Mathf.Cos(c.Day * .9f);
                layer.Color = Tint(0x94c1e3, (byte)(darkness * moon * 255));
                layer.Image(v.Studio.Art["glow"], v.X - v.HalfWidth * .63f, v.Y - v.HalfHeight * .5f, 13, 13);
                if (IslandSurvival.Gear(v.Player.Worn.Hand)?.Light > 0)
                {
                    layer.Color = Tint(0xffdfac, (byte)(darkness * 224));
                    float size = 3.9f + .08f * Mathf.Sin(7 * v.Time);
                    layer.Image(v.Studio.Art["glow"], v.Player.Position.x, v.Player.Position.y - 32, size, size);
                }
            }
            layer.Color = Color.white;
            layer.End();
        }
    }
}
