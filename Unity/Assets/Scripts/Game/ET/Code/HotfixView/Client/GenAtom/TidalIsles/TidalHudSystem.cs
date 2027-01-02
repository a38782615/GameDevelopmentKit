using TMPro;
using UnityEngine;
using static ET.Client.TidalHudGraphics;
using static ET.Client.TidalWorld;

namespace ET.Client
{
    public static class TidalHudSystem
    {
        internal static void DrawHud(this TidalMapView view)
        {
            TidalControls ui = view.Controls;
            float w = view.Width / view.UiScale, h = view.Height / view.UiScale;
            ui.Buttons.Clear();
            ui.LabelCount = 0;
            view.Chart.Begin(view.UiScale);
            view.Hud.Begin(view.UiScale);
            view.Props.Begin(view.UiScale);
            if (view.Loading || view.Failure != null)
            {
                view.Hud.Fill(0, 0, w, h, Tint(Deep, view.World == null ? (byte)255 : (byte)154));
                view.Icon("compass", w / 2, h / 2 - 36, .62f, Cream);
                view.Label(view.Failure ?? "正在绘制航图", w * .5f - 260, h * .5f + 48, 520, 52, 30, Cream);
            }
            else if (view.Controller.Building)
            {
                view.DrawConstruction(w, h);
            }
            else if (ui.Dialog == TidalAction.Controller)
            {
                view.ControllerPanel(w, h);
            }
            else if (ui.Dialog == TidalAction.Calendar)
            {
                view.CalendarPanel(w, h);
            }
            else if (view.InStudio())
            {
                view.DrawStudio(w, h);
            }
            else if (ui.Dialog == TidalAction.Revive)
            {
                view.Hud.Fill(0, 0, w, h, Tint(Deep, 180));
                var card = new Rect(w / 2 - 235, h / 2 - 117, 470, 234);
                view.Paper(card);
                view.Label($"生存了 {(int)(view.Player.Age / IslandSurvival.Day) + 1} 天", card.x, card.y + 21, 470, 54, 35);
                view.Label("生命耗尽，重新尝试这片群岛。", card.x, card.y + 84, 470, 35, 20, Brown);
                view.Pill(new Rect(w / 2 - 108, card.y + 145, 216, 48), "重新出发", TidalAction.Revive);
            }
            else if (ui.Dialog != TidalAction.None)
            {
                view.Dialog(w, h);
            }
            else if (!ui.Hidden)
            {
                view.Toolbar(w, h);
                view.Minimap(h);
                view.SurvivalHud(w, h);
                if (ui.Chosen >= 0) view.Entry(w);
                else if (ui.Ecology) view.Legend(w);
            }
            if (!ui.Hidden && !string.IsNullOrEmpty(ui.Notice))
            {
                float noticeY = h - (view.Controller.Building ? 191 : 126);
                view.Hud.Fill(w * .5f - 235, noticeY, 470, 44, Tint(Deep, 235));
                view.Label(ui.Notice, w * .5f - 230, noticeY, 460, 44, 18, Cream);
            }
            view.Props.End();
            view.Chart.End();
            view.Hud.End();
            view.DrawStick();
            for (int i = ui.LabelCount; i < ui.Labels.Count; i++)
            {
                if (ui.Labels[i].gameObject.activeSelf) ui.Labels[i].gameObject.SetActive(false);
            }
            view.HudDirty = false;
        }

        private static void Toolbar(this TidalMapView view, float w, float h)
        {
            TidalControls ui = view.Controls;
            if (view.Overview())
            {
                var brand = new Rect(23, 15, 288, 60);
                view.Paper(brand);
                view.Icon("compass", 58, 45, .25f, 0xffffff);
                view.Label("潮汐群岛", 89, 24, 116, 43, 27);
                view.Label($"{view.World.Seed:D6}", 205, 26, 88, 39, 19, Brown);
                view.Button(brand, TidalAction.Seed);
            }
            else
            {
                view.Paper(new Rect(23, 20, 274, 98));
                view.Icon("compass", 74, 69, .4f, 0xffffff);
                view.Label("潮汐群岛", 119, 27, 158, 45, 38);
                view.Hud.Fill(123, 74, 150, 1.6f, Tint(Brown, 174));
                view.Label($"种子  {view.World.Seed:D6}", 119, 78, 132, 26, 18, Brown);
                view.Icon("i-pen", 262, 91, .69f, Brown);
                view.Button(new Rect(25, 22, 270, 94), TidalAction.Seed);
            }
            var ecoRect = new Rect(w - 316, 23, 122, 47);
            view.Skin(ecoRect, ui.Ecology || ui.HoverButton == ui.Buttons.Count);
            view.Icon("i-leaf", w - 287, 45);
            view.Label("生态图", w - 275, 23, 68, 44, 21, Cream);
            view.Button(ecoRect, TidalAction.Ecology);
            view.Disc(w - 159, 46, ui.Paused ? "i-play" : "i-pause", TidalAction.Pause, ui.Paused);
            bool full = false;
        #if UNITY_EDITOR
            full = ui.Maximized != null && ui.Maximized.maximized;
        #endif
            view.Disc(w - 103, 46, full ? "i-back" : "i-full", TidalAction.Full, full);
            view.Disc(w - 47, 46, "i-help", TidalAction.Guide);
            view.Disc(w - 211, h - 47, "i-home", TidalAction.Home);
            view.Skin(new Rect(w - 178, h - 70, 154, 47), false);
            view.Icon("i-minus", w - 155, h - 48, .9f);
            view.Icon("i-plus", w - 47, h - 48, .9f);
            view.Hud.Fill(w - 133, h - 62, 1, 28, Tint(Cream, 115));
            view.Hud.Fill(w - 69, h - 62, 1, 28, Tint(Cream, 115));
            view.Label($"{Mathf.RoundToInt(view.Zoom * 100)}%", w - 131, h - 66, 60, 36, 20, Cream);
            view.Button(new Rect(w - 178, h - 70, 154, 47), TidalAction.Block);
            view.Button(new Rect(w - 178, h - 70, 46, 47), TidalAction.ZoomOut);
            view.Button(new Rect(w - 69, h - 70, 46, 47), TidalAction.ZoomIn);
        }

        private static void Minimap(this TidalMapView view, float h)
        {
            if (view.Overview())
            {
                view.Disc(49, h - 47, "i-map", TidalAction.Overview, true);
                return;
            }
            TidalControls ui = view.Controls;
            Rect r = ui.MapRect = new Rect(36, h - 171, 196, 140);
            view.Chart.Tile(r, new Vector4(0, 0, 1, 1));
            TidalLayer layer = view.Hud;
            layer.Border(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), 10, Tint(Ink));
            layer.Border(new Rect(r.x - 8, r.y - 8, r.width + 16, r.height + 16), 6, Tint(0xf2d590));
            view.Icon("compass", r.x + 20, r.y + 20, .16f, 0xffffff);
            float sx = r.width / Width, sy = r.height / Height;
            foreach (int index in ui.Matches)
            {
                TidalItem o = view.World.Items[index];
                view.Icon("dot", r.center.x + (float)o.X * sx, r.center.y + (float)o.Y * sy, .215f, 0xffffff);
            }
            float x = r.center.x + view.X * sx, y = r.center.y + view.Y * sy;
            float a = Mathf.Min(r.width / 2, view.HalfWidth * sx), b = Mathf.Min(r.height / 2, view.HalfHeight * sy);
            layer.Border(new Rect(x - a - 1, y - b - 1, a * 2 + 2, b * 2 + 2), 3, Tint(Cream));
            layer.Border(new Rect(x - a, y - b, a * 2, b * 2), 1.5f, Tint(Red));
            view.Icon("dot", x, y, .42f, 0xffffff);
            view.Hud.Fill(r.center.x + view.Player.Position.x * sx - 2, r.center.y + view.Player.Position.y * sy - 2,
                5, 5, Tint(0x174643));
            view.Button(r, TidalAction.Mini);
            view.Disc(227, h - 36, "i-map", TidalAction.Overview);
        }

        private static void Entry(this TidalMapView view, float w)
        {
            TidalControls ui = view.Controls;
            TidalItem item = view.World.Items[ui.Chosen];
            TidalSpecies species = view.Config.Species[(int)item.Kind];
            DRIslandGather rule = IslandSurvival.Rule(item.Kind);
            int animal = IslandWildlife.Index(item.Kind);
            float height = 425 + (rule == null ? 0 : 61) + (animal < 0 ? 0 : 61);
            var panel = new Rect(w - 338, 86, 314, height);
            float x = panel.x + 25;
            view.Paper(panel);
            view.CloseButton(panel);
            view.Label(species.Name, x, 102, 230, 43, 29, Ink, TextAlignmentOptions.Left);
            view.Hud.Fill(x, 150, 260, 1.5f, Tint(Brown, 150));
            ui.Portrait = new Rect(x, 154, 264, 192);
            view.Label($"{view.Config.Zones[item.Zone].Name}  •  群岛共 {view.World.Totals[(int)item.Kind]} 处",
                x, 350, 264, 29, 18, Red);
            view.Label(species.Description, x, 391, 264, 94, 20, Ink, TextAlignmentOptions.TopLeft);
            if (rule != null)
            {
                string tip = view.Player.Requirement(ui.Chosen, rule);
                view.Pill(new Rect(x + 7, 493, 248, 50), tip ?? rule.Name, TidalAction.Gather);
            }
            if (animal >= 0)
                view.Pill(new Rect(x + 7, rule == null ? 493 : 554, 248, 50), "查看动物动作", TidalAction.Wildlife, animal);
        }

        private static void Legend(this TidalMapView view, float w)
        {
            TidalControls ui = view.Controls;
            TidalWorld world = view.World;
            if (view.Zoom <= .25f && !ui.ExpandLegend)
            {
                string text = ui.Filter < 0 ? "展开生态分布" :
                    $"{view.Config.Zones[ui.Zone].Name} • {view.Config.Species[ui.Filter].Name}  {ui.Matches.Count} 处";
                view.Pill(new Rect(w * .5f - 128, view.Height / view.UiScale - 184, 256, 46), text, TidalAction.ExpandLegend);
                return;
            }
            int types = 0;
            if (ui.Zone >= 0)
            {
                for (int i = 0; i < world.Totals.Length; i++)
                    if (world.Counts[ui.Zone, i] > 0) types++;
            }
            int rows = (types + 1) / 2;
            var panel = new Rect(w - 359, 85, 335, 358 + 33 * rows);
            float x = panel.x + 22;
            view.Paper(panel);
            view.CloseButton(panel);
            view.Label("生态分布", x, 103, 230, 39, 28, Ink, TextAlignmentOptions.Left);
            for (int i = 0; i < world.Zones.Length; i++)
            {
                TidalZone zone = view.Config.Zones[i];
                int[] c = zone.Tint;
                var r = new Rect(x + (i % 3) * 98, 152 + (i / 3) * 35, 93, 31);
                bool active = ui.Zone == i;
                view.Hud.Fill(r.x, r.y, r.width, r.height, active ? Tint(Deep) : Tint(Brown, (byte)(ui.HoverButton == ui.Buttons.Count ? 68 : 23)));
                view.Hud.Fill(r.x + 7, r.y + 8, 15, 15, new Color32((byte)c[0], (byte)c[1], (byte)c[2], 255));
                view.Hud.Border(new Rect(r.x + 7, r.y + 8, 15, 15), 1, Tint(Ink, 160));
                view.Label(zone.Name, r.x + 24, r.y, 66, 31, 18, active ? Cream : Ink);
                view.Button(r, TidalAction.Zone, i);
            }
            string message = ui.Zone < 0 ? $"{world.Islands.Count} 座岛屿 • {world.Items.Count} 处物件。深浅海水、植被与岩地按颜色区分。"
                : $"{view.Config.Zones[ui.Zone].Description} 共 {world.Zones[ui.Zone].Count} 处物件。";
            view.Label(message, x, 301, 290, 76, 18, Brown, TextAlignmentOptions.TopLeft);
            int n = 0;
            if (ui.Zone >= 0)
            {
                for (int i = 0; i < world.Totals.Length; i++)
                {
                    int count = world.Counts[ui.Zone, i];
                    if (count == 0) continue;
                    var r = new Rect(x + n % 2 * 147, 378 + n / 2 * 33, 142, 29);
                    bool active = ui.Filter == i;
                    int color = active ? Cream : Ink;
                    view.Hud.Fill(r.x, r.y, r.width, r.height, active ? Tint(Red) : Tint(Brown, (byte)(ui.HoverButton == ui.Buttons.Count ? 68 : 24)));
                    view.Label(view.Config.Species[i].Name, r.x + 7, r.y, 88, 29, 17, color, TextAlignmentOptions.Left);
                    view.Label(count.ToString(), r.x + 92, r.y, 43, 29, 17, color, TextAlignmentOptions.Right);
                    view.Button(r, TidalAction.Species, i);
                    n++;
                }
            }
            string hint = ui.Zone < 0 ? "点击色块，前往该生态区" : ui.Filter < 0 ? "点击物种，逐个查看分布位置" :
                $"{view.Config.Species[ui.Filter].Name} {ui.Occurrence + 1}/{ui.Matches.Count}  •  再次点击前往下一处";
            view.Label(hint, x, panel.yMax - 53, 292, 31, 16, Red);
        }

        private static void Dialog(this TidalMapView view, float w, float h)
        {
            TidalControls ui = view.Controls;
            bool seed = ui.Dialog == TidalAction.Seed;
            view.Hud.Fill(0, 0, w, h, Tint(0x112a2b, 130));
            view.Button(new Rect(0, 0, w, h), TidalAction.Close);
            float height = seed ? 290 : 431;
            Rect panel = new Rect(w / 2 - 252, (h - height) / 2, 504, height);
            float x = panel.x + 40, y = panel.y;
            view.Paper(panel);
            view.CloseButton(panel);
            view.Label(seed ? "绘制新航图" : "航图指南", x, y + 26, 420, 45, 31);
            if (seed)
            {
                view.Label("输入 1 至 9 位数字。生成后会重置建筑、背包和进度。", x, y + 76, 424, 31, 17, Brown);
                view.Hud.Fill(x + 49, y + 122, 259, 53, Tint(ui.ReplaceSeed ? 0xf2c884 : 0xfff6d9));
                view.Hud.Border(new Rect(x + 49, y + 122, 259, 53), 2, Tint(Brown));
                view.Label(ui.SeedText, x + 52, y + 122, 253, 53, 28);
                view.Disc(x + 347, y + 149, "i-dice", TidalAction.Roll);
                view.Pill(new Rect(w / 2 - 91, y + 202, 182, 49), "生成群岛", TidalAction.Build);
            }
            else
            {
                const string guide = "摇杆、WASD 或点地移动，Shift 奔跑。点物件采集。B 行囊，T 演练场，C 控制器和生存。\n\n" +
                    "R 制作或收放火把。L 放置或开关篝火，V 添柴。J 建造，围出至少 10 格可挡雨。Q 开关门。K 查看季节。\n\n" +
                    "E 生态图，M 全图，H 起始海滩，空格暂停，G 隐藏界面，F 最大化。点种子可重建地图。";
                view.Label(guide, x, y + 89, 426, 245, 20, Ink, TextAlignmentOptions.TopLeft);
                view.Pill(new Rect(w / 2 - 126, y + 348, 252, 48), ui.Saving ? "正在导出" : "导出地图数据 • JSON", TidalAction.Save);
            }
        }
    }
}
