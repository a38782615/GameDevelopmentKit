using UnityEngine;
using static ET.Client.TidalHudGraphics;
using static ET.Client.IslandSite;

namespace ET.Client
{
    public static class IslandBuildHud
    {
        private static void Option(this TidalMapView v, Rect r, string label, TidalAction action, int index = 0,
            bool selected = false, bool enabled = true)
        {
            bool hover = v.Controls.HoverButton == v.Controls.Buttons.Count;
            int color = !enabled ? 0x405859 : selected ? 0xa24724 : hover ? 0x2b7568 : 0x173f3c;
            v.Hud.Fill(r.x, r.y, r.width, r.height, Tint(color));
            v.Hud.Border(r, selected ? 2 : 1.35f, Tint(!enabled ? 0x657574 : selected ? 0xffd878 : 0xc29b65));
            v.Label(label, r.x, r.y - 1, r.width, r.height, 20, enabled ? Cream : 0xbcc5b6);
            v.Button(r, enabled ? action : TidalAction.Block, index);
        }

        internal static void DrawConstruction(this TidalMapView v, float width, float height)
        {
            IslandSurvivor p = v.Player;
            var c = v.Controller;
            IslandPlan plan = c.Plan;
            bool cottage = c.Tool == IslandTool.Cottage;
            const float w = 966;
            float x = (width - w) * .5f, y = height - 135;
            TidalLayer hud = v.Hud;
            Rect header = new Rect(21, 16, 343, 86);
            v.Paper(header);
            v.Button(header, TidalAction.Block);
            v.Icon("compass", 68, 59, .32f, 0xffffff);
            v.Label("海岛建造", 111, 26, 134, 38, 29);
            v.Label("时间暂停", 248, 31, 92, 31, 17, Red);
            v.Label($"房间 {p.Site.Rooms} 间    室内 {p.Site.Floor.Count} 格", 108, 62, 226, 26, 17, Brown);
            float left = width - 537;
            var stock = new Rect(left, 24, 364, 56);
            hud.Fill(stock.x, stock.y, stock.width, stock.height, Tint(0x132f31, 244));
            hud.Border(stock, 1.4f, Tint(0xdba964));
            v.Button(stock, TidalAction.Block);
            v.Picture(BrickId, new Rect(left + 9, 29, 42, 44), .94f);
            v.Label($"砖块 {p.Quantity(BrickId)}", left + 53, 27, 84, 48, 20, Cream);
            v.Picture(DoorId, new Rect(left + 135, 29, 36, 44), .94f);
            v.Label($"木门 {p.Quantity(DoorId)}", left + 171, 27, 72, 48, 20, Cream);
            v.Picture(FireId, new Rect(left + 248, 29, 36, 44), 1);
            v.Label($"篝火 {p.Quantity(FireId)}", left + 283, 27, 74, 48, 20, Cream);
            v.Pill(new Rect(width - 154, 28, 133, 48), "完成   J", TidalAction.Construction);

            float gap = left - 390;
            float cx = 377 + gap / 2;
            string hint = c.Tool switch
            {
                IslandTool.Cottage => "点选位置  •  方向键微调  •  门朝" + (c.Rotation switch { 0 => "下", 1 => "左", 2 => "上", _ => "右" }),
                IslandTool.Wall => "点击或拖动砌墙，围出至少 10 格净空。",
                IslandTool.Door => "点击空地装门，替换墙体会返还砖块。",
                IslandTool.Campfire => "点按干燥地面生火，靠近按 L 开关。",
                _ => "点击或拖动拆除，回收建材与篝火。"
            };
            float span = Mathf.Min(608, gap);
            hud.Fill(cx - span / 2, 29, span, 44, Tint(0x122f32, 221));
            v.Button(new Rect(cx - span / 2, 29, span, 44), TidalAction.Block);
            v.Label(hint, cx - span / 2 + 6, 28, span - 12, 44, 16, Cream);
            var panel = new Rect(x, y, w, 119);
            hud.Fill(x + 3, y + 5, w, 119, Tint(0x1e160d, 113));
            hud.Fill(x, y, w, 119, Tint(0x0e3034, 249));
            hud.Border(panel, 1.8f, Tint(0xf1c280));
            hud.Border(new Rect(x + 5, y + 5, w - 10, 109), 1, Tint(0x43605b));
            v.Button(panel, TidalAction.Block);
            v.Option(new Rect(x + 16, y + 16, 104, 48), "1  砖房", TidalAction.Tool, 0, cottage);
            v.Option(new Rect(x + 128, y + 16, 104, 48), "2  砖墙", TidalAction.Tool, 1, c.Tool == IslandTool.Wall);
            v.Option(new Rect(x + 240, y + 16, 104, 48), "3  木门", TidalAction.Tool, 2, c.Tool == IslandTool.Door);
            v.Option(new Rect(x + 352, y + 16, 104, 48), "4  拆除", TidalAction.Tool, 3, c.Tool == IslandTool.Remove);
            v.Option(new Rect(x + 464, y + 16, 104, 48), "5  篝火", TidalAction.Tool, 4, c.Tool == IslandTool.Campfire);
            v.Option(new Rect(x + 585, y + 16, 101, 48), c.Tool == IslandTool.Campfire ? "找身旁" : "找空地", TidalAction.Plot);
            v.Option(new Rect(x + 694, y + 16, 99, 48), "旋转 R", TidalAction.Rotate, enabled: cottage);
            bool valid = c.Preview >= 0 && plan.Error == null;
            v.Option(new Rect(x + 801, y + 16, 149, 48), c.Tool == IslandTool.Remove ? "拆除  Enter" : "建造  Enter",
                TidalAction.Place, selected: true, enabled: valid);
            string cost = c.Preview < 0 ? "选择地格" : plan.Error;
            if (valid)
            {
                string prefix = cottage ? "净空 12 格   •   " : "";
                string brickVerb = plan.Bricks < 0 ? "回收" : "消耗";
                string doorVerb = plan.Doors < 0 ? "回收" : "消耗";
                cost = prefix;
                if (plan.Bricks != 0) cost += $"{brickVerb}砖块 ×{Mathf.Abs(plan.Bricks)}";
                if (plan.Doors != 0) cost += $"   {doorVerb}木门 ×{Mathf.Abs(plan.Doors)}";
                if (plan.Fires != 0) cost += plan.Fires > 0 ? "消耗篝火 ×1" : $"   回收篝火 ×{-plan.Fires}";
                if (plan.Cover.Count > 0) cost += $"   •   暂移小物 {plan.Cover.Count} 处";
            }
            v.Label(cost, x + 20, y + 70, 551, 35, 17, valid ? 0xa4ebc7 : 0xffb57a);
            v.Label("右键拖动或 WASD 平移   •   滚轮缩放", x + 572, y + 70, 378, 35, 16, 0xb8d6c6);
            v.Disc(width - 101, height - 47, "i-minus", TidalAction.ZoomOut);
            v.Disc(width - 46, height - 47, "i-plus", TidalAction.ZoomIn);
        }
    }
}
