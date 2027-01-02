using Unity.Mathematics;
using UnityEngine;
using static ET.Client.TidalHudGraphics;

namespace ET.Client
{
    public static class IslandAtmosphereSystem
    {
        internal static float PlantWind(TidalItem item, float time) =>
            Mathf.Sin(time * 1.65f + (float)item.Phase) * .041f +
            Mathf.Sin(time * 3.5f + (float)item.Phase) * .012f;

        // 只更新材质参数，季节和积雪变化不重新生成生态纹理或重建整张地形。
        internal static void ApplyClimate(this TidalMapView v)
        {
            IslandClimate c = v.Player.Climate;
            v.TerrainMaterial.SetVector("_Climate", v.Controls.Ecology ? Vector4.zero :
                new Vector4(c.Snow, c.Wetness, c.SeasonIndex + 1, c.Clouds));
        }

        private static float Fraction(int n, int salt)
        {
            uint x = unchecked((uint)(n * 374761393 + salt * 668265263));
            x = (x ^ (x >> 13)) * 1274126177u;
            return ((x ^ (x >> 16)) >> 8) / 16777216f;
        }

        internal static void DrawWeather(this TidalMapView v)
        {
            var stats = v.Atmosphere;
            stats.RainCount = stats.SnowCount = stats.RoofCount = 0;
            float scale = v.Scale();
            TidalLayer layer = v.Weather;
            layer.Begin(scale, v.Width * .5f - v.X * scale, v.Height * .5f - v.Y * scale);
            if (v.Loading || v.Lights.Blackout || v.Zoom <= .25f || v.InStudio() || v.Controls.Ecology || v.Controller.Building || !stats.Effects)
            {
                layer.End();
                return;
            }
            IslandClimate c = v.Player.Climate;
            if (c.Intensity < .001f) { layer.End(); return; }
            bool snow = c.Snowing;
            float width = v.Width + 140 * v.UiScale, height = v.Height + 100 * v.UiScale;
            int count = (int)((snow ? 210 : 390) * (.25f + .75f * c.Intensity));
            float size = v.UiScale / scale;
            int seed = v.World.Seed;
            TidalSprite[] flakes = v.Sprites[snow ? "climate-snow" : "climate-rain"];
            for (int i = 0; i < count; i++)
            {
                float a = Fraction(i, seed), b = Fraction(i, seed + 17), phase = Fraction(i, seed + 91);
                float fall = snow ? 30 + 28 * a : 570 + 190 * a;
                float x = Mathf.Repeat(a * width + v.Time * c.Wind * (snow ? 10 : 49) +
                    (snow ? Mathf.Sin(v.Time * .74f + phase * 30) * 19 : 0), width) - 70 * v.UiScale;
                float y = Mathf.Repeat(b * height + v.Time * fall * v.UiScale, height) - 50 * v.UiScale;
                Vector2 at = v.Position(new Vector2(x, y));
                float2 end = new float2(at.x, at.y);
                if (v.Player.Site.UnderRoof(end) || !snow && v.Player.Site.UnderRoof(end - new float2(8, 25) * size))
                {
                    stats.RoofCount++;
                    continue;
                }
                float factor = (.3f + a * .45f) * size;
                layer.Color = Tint(snow ? 0xf4fbff : 0xd2edfa, (byte)((snow ? 213 : 154) * c.Intensity));
                layer.Image(flakes[snow ? i % flakes.Length : 0], end.x, end.y, factor, factor,
                    snow ? v.Time * (.1f + phase * .2f) : -.21f * c.Wind);
                if (snow) { stats.SnowCount++; continue; }
                stats.RainCount++;
                if (i % 7 != 0) continue;
                float foot = Mathf.Repeat(phase + v.Time * 1.7f, 1);
                if (foot > .76f) continue;
                layer.Color = Tint(0xd5eaf4, (byte)(92 * (1 - foot) * c.Intensity));
                layer.Image(v.Sprites["climate-splash"][(int)(foot * 4)], end.x, end.y, size * .43f, size * .43f);
            }
            layer.End();
        }

        internal static void SnowOnItem(this TidalMapView v, TidalLayer layer, TidalItem item, float x, float y)
        {
            float snow = v.Player.Climate.Snow;
            if (snow < .02f || v.Controls.Ecology || item.Zone < 6 || item.Kind == TidalKind.Crab) return;
            float s = (float)item.Size, sx = s * item.Flip, wind = PlantWind(item, v.Time);
            Color prior = layer.Color;
            layer.Color = Tint(0xffffff, (byte)(math.saturate(snow * 1.6f) * prior.a * 236));
            string surface = item.Kind switch
            {
                TidalKind.Palm => "climate-cover-top",
                TidalKind.Tree or TidalKind.Mangrove => "climate-cover-crown",
                TidalKind.Bamboo => "climate-cover-bamboo",
                TidalKind.Berry => "climate-cover-berry",
                TidalKind.Rock => "climate-cover-rock",
                TidalKind.Ore => "climate-cover-ore",
                TidalKind.Chest => "climate-cover-chest",
                _ => null
            };
            if (surface != null)
            {
                TidalSprite[] covers = v.Sprites[surface];
                TidalSprite cover = covers[item.Variant % covers.Length];
                switch (item.Kind)
                {
                    case TidalKind.Palm:
                        layer.Image(cover, x - 42 * sx, y - 133 * s, sx, s * (1 + wind * .48f), wind * item.Flip);
                        break;
                    case TidalKind.Tree:
                    case TidalKind.Mangrove:
                        layer.Image(cover, x, y - 101 * s, sx, s * (1 + wind * .32f), .6f * wind * item.Flip);
                        break;
                    case TidalKind.Bamboo:
                    case TidalKind.Berry: layer.Image(cover, x, y, sx, s, 0, wind * 1.45f); break;
                    default: layer.Image(cover, x, y, sx, s); break;
                }
                layer.Color = prior;
                return;
            }
            switch (item.Kind)
            {
                case TidalKind.Sprout: case TidalKind.Grass: case TidalKind.Reed:
                    layer.Image(v.Sprites["climate-cap"][3], x, y - 5 * s, .43f * s, .36f * s);
                    break;
            }
            layer.Color = prior;
        }

        internal static void SnowOnBlock(this TidalMapView v, TidalLayer layer, float2 at)
        {
            float snow = v.Player.Climate.Snow;
            if (snow < .02f || v.Controls.Ecology || v.Controller.Building) return;
            layer.Color = Tint(0xffffff, (byte)(math.saturate(snow * 1.6f) * 244));
            layer.Image(v.Sprites["climate-cap"][2], at.x, at.y - 59, .44f, .45f);
            layer.Color = Color.white;
        }
    }
}
