using UnityEngine;

namespace ET.Client
{
    public static class IslandWildlife
    {
        internal const int Count = 7;

        internal static string Name(int index) => index switch
        {
            0 => "青礁海龟", 1 => "白翅海鸥", 2 => "栗尾海獭", 3 => "沙蟹", 4 => "发光水母", 5 => "鱼群", _ => "萤火虫"
        };

        internal static string Habitat(int index) => index switch
        {
            0 => "礁石浅滩", 1 => "海岸上空", 2 => "潮间带", 3 => "沙滩", 4 => "近海与外洋", 5 => "深水区", _ => "夏夜草丛"
        };

        internal static string ActionName(int index, int action)
        {
            if (action == 0) return "待机";
            if (action == 3) return "休息";
            return index switch
            {
                0 => action == 1 ? "划水" : "缩头",
                1 => action == 1 ? "飞行" : "啄食",
                2 => action == 1 ? "奔跑" : "捧贝",
                3 => action == 1 ? "横行" : "挥钳",
                4 => action == 1 ? "漂游" : "收缩",
                6 => action == 1 ? "飞舞" : "闪光",
                _ => action == 1 ? "巡游" : "冲刺"
            };
        }

        internal static int Index(TidalKind kind) => kind switch
        {
            TidalKind.Crab => 3, TidalKind.Jelly => 4, TidalKind.Shoal => 5, _ => -1
        };

        internal static string Icon(int index) => index switch
        {
            0 => "turtle", 1 => "bird", 2 => "otterHead", 3 => "crab", 4 => "bell", 5 => "reefFish", _ => "fly-icon"
        };

        internal static void DrawWildlife(this TidalMapView view, float phase, float x, float y, float scale, int facing, int index, IslandWildlifePose action)
        {
            TidalLayer layer = view.Stage;
            var art = view.Studio.Art;
            float t = phase * Mathf.PI * 2;
            float bob = Mathf.Sin(t), wave = (1 - Mathf.Cos(t)) * .5f;
            bool move = action == IslandWildlifePose.Move;
            bool work = action == IslandWildlifePose.Special;
            bool rest = action == IslandWildlifePose.Rest;
            float swing = move ? Mathf.Sin(t * 2) : bob * (rest ? .05f : .35f);
            float sx = scale * facing;
            layer.Color = Color.white;
            if (index == 3 && move) x += 48 * sx * bob;
            if (index < 4) layer.Image(art["shade"], x, y, scale * 1.24f, scale);
            switch (index)
            {
                case 0:
                    y -= scale * (rest ? 34 + bob : 40 + 4 * swing);
                    float retract = rest ? 1 : work ? Mathf.Min(1, wave * 1.35f) : 0;
                    layer.Image(art["flipper"], x - (47 - retract * 24) * sx, y + 8 * scale, -.88f * sx, .84f * scale, facing * (.32f - swing * .51f));
                    layer.Image(art["turtleHead"], x + sx * (39 - 47 * retract), y - 5 * scale, sx, scale, facing * bob * .09f);
                    layer.Image(art["turtle"], x, y, sx, scale);
                    layer.Image(art["flipper"], x + sx * 26, y + 7 * scale, sx, scale, facing * (-.18f + swing * .8f + retract * .88f));
                    break;
                case 1:
                    float fly = move ? 43 + 10 * bob : 0;
                    y -= scale * (rest ? 32 + bob : 44 + fly + 3 * bob);
                    float tilt = rest ? .36f : work ? wave * .8f : bob * .07f;
                    if (!rest)
                    {
                        for (int i = -1; i <= 1; i += 2)
                            layer.Image(art["foot"], x + i * sx * 12, y + 19 * scale, sx, scale, facing * (move ? .98f : i * .1f));
                    }
                    layer.Image(art["bird"], x, y, sx, scale, facing * tilt);
                    layer.Image(art["beak"], x + sx * (48 * Mathf.Cos(tilt) + 8 * Mathf.Sin(tilt)),
                        y + scale * (48 * Mathf.Sin(tilt) - 8 * Mathf.Cos(tilt)), sx, scale, facing * tilt);
                    layer.Image(art["wing"], x + sx * 9, y, sx, scale, facing * (rest ? -.47f : tilt * .4f + swing * .74f));
                    break;
                case 2:
                    y -= scale * (rest ? 44 + bob : 58 + (move ? 9 * Mathf.Abs(swing) : bob * 3));
                    layer.Image(art["tail"], x - 24 * sx, y + 18 * scale, sx, scale, facing * (swing * .48f));
                    for (int i = -1; i <= 1; i += 2)
                        layer.Image(art["paw"], x + sx * i * 23, y + 33 * scale, sx * .87f, scale * .64f, facing * i * swing * .91f);
                    layer.Image(art["otter"], x, y, sx, scale);
                    layer.Image(art["otterHead"], x + 5 * sx, y - (rest ? 41 + bob : 65 + bob * 3) * scale, sx, scale,
                        facing * (rest ? .34f : .08f * bob));
                    if (work) layer.Image(art["shell"], x + sx * 8, y - (9 + 4 * bob) * scale, sx * .8f, scale * .8f);
                    for (int i = -1; i <= 1; i += 2)
                        layer.Image(art["paw"], x + sx * i * 32, y - 14 * scale, sx * .9f, scale * .91f,
                            facing * i * (rest ? 1.6f : work ? 1.14f + bob * .12f : swing * .67f));
                    break;
                case 3:
                    // 同侧三条腿错开踏步，相对的钳交替抬起。
                    y -= scale * (rest ? 33 + bob : 46 + 4 * swing);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int leg = 0; leg < 3; leg++)
                        {
                            float stride = move ? Mathf.Sin(3 * t + leg * 2.1f) * .3f : swing * .18f;
                            layer.Image(art["crabLeg"], x + side * sx * (46 - 8 * leg), y + (8 + leg * 5) * scale,
                                side * sx, scale, facing * (side * (leg * .37f - .27f) + stride));
                        }
                    }
                    layer.Image(art["crab"], x, y, sx, scale);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float lift = rest ? .92f : work ? -.49f + side * .65f * Mathf.Sin(2 * t) : .11f + swing * .24f;
                        layer.Image(art["claw"], x + side * sx * 46, y + scale * 4, side * sx, scale, facing * side * lift);
                    }
                    break;
                case 4:
                    float pulse = rest ? .04f * wave : work ? wave : .33f * wave;
                    x += move ? sx * 46 * bob : 0;
                    y -= (rest ? 72 + bob * 2 : 122 + (move ? 18 * Mathf.Sin(2 * t) : bob * 7)) * scale;
                    layer.DrawJelly(view.Studio.Glow, x, y, sx, t, pulse, rest ? .32f : IslandBioluminescence.BellGlow(t), rest);
                    break;
                case 5:
                    // 尾鳍的支点随鱼身旋转，三条鱼错相变换队形。
                    for (int i = -1; i <= 1; i++)
                    {
                        float beat = t + i * .55f;
                        float swim = move ? 38 * Mathf.Sin(beat) : work ? 63 * Mathf.Pow(wave, 3) - 23 : 0;
                        float fx = x + sx * ((i == 0 ? 37 : -44) + swim);
                        float fy = y + scale * ((rest ? -63 : -90) + i * (rest ? 38 : 52) + (rest ? 2 : move ? 13 : 6) * Mathf.Sin(beat * 2));
                        float size = scale * (i == 0 ? 1.04f : .79f);
                        float angle = (rest ? .035f : move ? .23f : .1f) * Mathf.Cos(beat * 2);
                        float fin = (rest ? .07f : .45f) * Mathf.Sin(beat * (work ? 5 : move ? 3 : 2));
                        layer.Image(art["fin"], fx - facing * 32 * size * Mathf.Cos(angle), fy - 32 * size * Mathf.Sin(angle),
                            facing * size, size, facing * (angle + fin));
                        layer.Image(art["reefFish"], fx, fy, facing * size, size, facing * angle);
                    }
                    break;
                case 6:
                    float light = rest ? .16f : work ? .075f + .925f * Mathf.Pow(Mathf.Sin(t), 4) : .32f + .66f * wave;
                    x += sx * ((move ? 58 : rest ? 0 : 8) * bob - 26);
                    y -= scale * (rest ? 10 : 67 + (move ? 25 * Mathf.Sin(t * 2) : 8 * bob));
                    layer.DrawFirefly(view.Studio.Glow, x, y, sx * 1.28f, Mathf.Sin(t * (move ? 6 : 8)), light, rest);
                    break;
            }
        }
    }
}
