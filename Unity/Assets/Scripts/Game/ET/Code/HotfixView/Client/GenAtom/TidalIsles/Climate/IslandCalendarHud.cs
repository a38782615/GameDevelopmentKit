using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static ET.Client.TidalHudGraphics;

namespace ET.Client
{
    public static class IslandCalendarHud
    {
        private static void Choice(this TidalMapView v, Rect r, string text, TidalAction action, int index, bool selected)
        {
            bool hover = v.Controls.HoverButton == v.Controls.Buttons.Count;
            v.Hud.Fill(r.x, r.y, r.width, r.height, Tint(selected ? 0x2f6d62 : hover ? 0x387f6f : 0x163e3e));
            v.Hud.Border(r, selected ? 2 : 1.2f, Tint(selected ? 0xf8cc7d : 0xa88557));
            v.Label(text, r.x, r.y, r.width, r.height, 20, selected ? 0xffdda0 : Cream);
            v.Button(r, action, index);
        }

        internal static void CalendarBadge(this TidalMapView v)
        {
            IslandClimate c = v.Player.Climate;
            var r = new Rect(315, 78, 228, 63);
            v.Hud.Fill(r.x, r.y, r.width, r.height, Tint(0x173c3d, 231));
            v.Hud.Border(r, 1.25f, Tint(0xb79967, 223));
            v.Hud.Color = Color.white;
            v.Hud.Image(v.Sprites["climate-season"][c.SeasonIndex], r.x + 28, r.y + 30, .95f, .95f);
            v.Label($"第{c.Year}年  {c.Season.Name} {c.SeasonDay}/{c.Season.Days}", r.x + 50, r.y + 4, 172, 26, 17, Cream);
            v.Label($"{c.ClockText()}  {c.SkyName()} {c.Temperature:0}℃  K", r.x + 48, r.y + 31, 176, 25, 16, 0xc6e0d1);
            v.Button(r, TidalAction.Calendar);
            if (c.Speed <= 1) return;
            v.Hud.Fill(r.x + 136, r.yMax + 5, 92, 27, Tint(0x8a4829, 235));
            v.Label($"时间 ×{c.Speed:0}", r.x + 136, r.yMax + 4, 92, 28, 15, Cream);
        }

        private static void Dial(this TidalMapView v, float x, float y)
        {
            IslandClimate c = v.Player.Climate;
            v.Hud.Color = Color.white;
            v.Hud.Image(v.Sprites["disc"][0], x, y, 2.55f, 2.55f);
            for (int i = 0; i < 16; i++)
            {
                float a = -Mathf.PI / 2 + i * Mathf.PI / 8;
                float b = a + Mathf.PI / 8 * .78f;
                int color = i / 16f < c.DuskStart ? 0xe9c070 : i / 16f < c.NightStart ? 0xb56c45 : 0x7f91af;
                for (int k = 0; k < 4; k++)
                {
                    float t = Mathf.Lerp(a, b, k / 4f), end = Mathf.Lerp(a, b, (k + 1) / 4f);
                    v.Hud.Line(x + Mathf.Cos(t) * 50, y + Mathf.Sin(t) * 50,
                        x + Mathf.Cos(end) * 50, y + Mathf.Sin(end) * 50, 8, Tint(color));
                }
            }
            float hand = c.DayProgress * Mathf.PI * 2 - Mathf.PI / 2;
            v.Hud.Line(x, y, x + Mathf.Cos(hand) * 41, y + Mathf.Sin(hand) * 41, 3, Tint(0xffe5aa));
            v.Hud.Color = Color.white;
            int icon = c.Intensity > .01f ? c.Snowing ? 3 : 2 : c.Clouds > .4f ? 1 : 0;
            v.Hud.Image(v.Sprites["climate-weather"][icon], x, y - 3, 1.07f, 1.07f);
            v.Label(c.ClockText(), x - 50, y + 62, 100, 31, 23, Brown);
        }

        internal static void CalendarPanel(this TidalMapView v, float w, float h)
        {
            v.Hud.Fill(0, 0, w, h, Tint(0x10272e, 145));
            v.Button(new Rect(0, 0, w, h), TidalAction.Close);
            var card = new Rect((w - 884) * .5f, (h - 626) * .5f, 884, 626);
            v.Paper(card);
            v.CloseButton(card);
            float x = card.x, y = card.y;
            IslandClimate c = v.Player.Climate;
            v.Label("时序与天候", x + 34, y + 15, 220, 51, 33, Ink, TextAlignmentOptions.Left);
            v.Label("480 秒一天  ·  四季循环  ·  面板内暂停", x + 282, y + 25, 490, 33, 19, Brown, TextAlignmentOptions.Left);
            v.Hud.Fill(x + 32, y + 76, 820, 1.3f, Tint(Brown, 132));
            v.Dial(x + 109, y + 151);
            v.Label($"第 {c.Day} 天   ·   第 {c.Year} 年", x + 205, y + 91, 569, 43, 31, Ink, TextAlignmentOptions.Left);
            v.Label($"{c.Season.Name}  第 {c.SeasonDay} / {c.Season.Days} 天    {IslandCalendar.PhaseName(c.Phase)}    {c.Temperature:0}℃",
                x + 206, y + 140, 610, 34, 23, Brown, TextAlignmentOptions.Left);
            v.Label($"{c.SkyName()}  ·  地面积雪 {c.Snow * 100:0}%  ·  湿润 {c.Wetness * 100:0}%  ·  {(c.Mode == IslandSky.Auto ? "自然天气" : "手动天气")}",
                x + 206, y + 179, 620, 32, 19, 0x37665c, TextAlignmentOptions.Left);
            v.Label("预览季中", x + 33, y + 230, 100, 29, 16, Brown, TextAlignmentOptions.Left);
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x + 33 + i * 207, y + 263, 197, 47);
                v.Choice(r, $"{c.Cycle[i].Name}   {c.Cycle[i].Days} 天", TidalAction.Season, i, c.SeasonIndex == i);
            }
            v.Label("时段", x + 33, y + 327, 80, 36, 20, Brown, TextAlignmentOptions.Left);
            for (int i = 0; i < 3; i++)
                v.Choice(new Rect(x + 108 + i * 128, y + 326, 119, 41), IslandCalendar.PhaseName((IslandPhase)i),
                    TidalAction.DayPhase, i, c.Phase == (IslandPhase)i);
            v.Label($"白昼 {Mathf.RoundToInt(c.DuskStart * 16)} 格  ·  黄昏 {Mathf.RoundToInt((c.NightStart - c.DuskStart) * 16)} 格  ·  黑夜 {Mathf.RoundToInt((1 - c.NightStart) * 16)} 格",
                x + 518, y + 327, 334, 37, 17, Brown);
            v.Label("天气", x + 33, y + 385, 80, 37, 20, Brown, TextAlignmentOptions.Left);
            for (int i = 0; i < 4; i++)
            {
                string text = i == 0 ? "自然" : i == 1 ? "晴朗" : i == 2 ? "降雨" : "降雪";
                v.Choice(new Rect(x + 108 + i * 187, y + 384, 178, 41), text, TidalAction.Sky, i, (int)c.Mode == i);
            }
            v.Label("流速", x + 33, y + 443, 80, 37, 20, Brown, TextAlignmentOptions.Left);
            for (int i = 0; i < 3; i++)
            {
                int speed = i == 0 ? 1 : i == 1 ? 5 : 20;
                v.Choice(new Rect(x + 108 + i * 113, y + 442, 104, 41), $"×{speed}", TidalAction.ClockRate, i, c.Speed == speed);
            }
            v.Choice(new Rect(x + 462, y + 442, 163, 41), "下一天", TidalAction.NextDay, 0, false);
            v.Choice(new Rect(x + 640, y + 442, 210, 41), v.Atmosphere.Effects ? "降水特效  显示" : "降水特效  隐藏",
                TidalAction.WeatherEffects, 0, v.Atmosphere.Effects);
            v.Hud.Fill(x + 33, y + 503, 818, 1.2f, Tint(Brown, 120));
            string hint = Gamepad.current != null ? "LB / RB 切季  ·  方向键换时段  ·  A 变速  ·  X 下一天  ·  Y 换天气" :
                "季节与时段可预览，背包和建筑保留。返回地图后继续推进，快进也会加速生存消耗。";
            v.Label(hint, x + 34, y + 513, 816, 38, 17, Brown);
            bool active = c.FireflyActivity() >= .004f;
            v.Label("观察栖息地", x + 34, y + 553, 119, 46, 19, Brown, TextAlignmentOptions.Left);
            if (active) v.Choice(new Rect(x + 155, y + 555, 198, 43), "寻找萤火虫", TidalAction.SeekWildlife, 0, false);
            else v.Label("夏季黄昏后可寻萤", x + 155, y + 554, 198, 43, 18, 0x466756);
            v.Choice(new Rect(x + 365, y + 555, 198, 43), "寻找发光水母", TidalAction.SeekWildlife, 1, false);
            v.Pill(new Rect(x + 659, y + 559, 192, 43), "返回群岛   K", TidalAction.Close);
        }
    }
}
