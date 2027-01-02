using TMPro;
using UnityEngine;
using static ET.Client.TidalHudGraphics;

namespace ET.Client
{
    public static class IslandStudioHud
    {
        private const float Width = 1256;
        private const float Height = 740;
        private const int Ocean = 0x143d40;
        private const int Accent = 0x287567;
        private const int Gold = 0xffcf78;
        private const int Sand = 0xffefc7;
        private const int Rust = 0x923e2d;
        private const int Sky = 0x92d0be;
        private const TextAlignmentOptions Left = TextAlignmentOptions.Left;

        private static string PoseName(int pose) => pose switch
        {
            0 => "待机", 1 => "走路", 2 => "奔跑", 3 => "采集",
            4 => "挥击", 5 => "进食", 6 => "受伤", 7 => "休息", _ => "敷药"
        };

        private static string Category(this DRIslandItem item) => item.Kind switch
        {
            "Head" => "头戴", "Body" => "身体", "Hand" => "手持",
            "Food" => "食物", "Remedy" => "药品", "Building" => "建材", _ => "材料"
        };

        private static void Box(this TidalLayer layer, Rect r, int color, int border, float width = 1)
        {
            layer.Fill(r.x, r.y, r.width, r.height, Tint(color));
            layer.Border(r, width, Tint(border));
        }

        private static void Sheet(this TidalMapView v, Rect r)
        {
            v.Props.Tile(r, v.Studio.Art["panel"].UV);
            v.Props.Border(r, 2, Tint(0x69472b));
            v.Props.Border(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), 1, Tint(0xa07640, 155));
        }

        private static void Chip(this TidalMapView v, Rect r, string text, TidalAction action, int index = 0,
            bool selected = false, bool enabled = true, float size = 19)
        {
            bool hover = enabled && v.Controls.HoverButton == v.Controls.Buttons.Count;
            int fill = !enabled ? 0xd0bc91 : hover ? 0x368875 : selected ? Accent : Ocean;
            v.Props.Box(r, fill, selected || hover ? Gold : 0x845d35, selected ? 2 : 1);
            v.Label(text, r.x, r.y - 1, r.width, r.height, size, enabled ? selected ? 0xffedaa : Sand : 0x735d43);
            v.Button(r, enabled ? action : TidalAction.Block, index);
        }

        internal static void Picture(this TidalMapView v, string key, Rect box, float ratio = .8f)
        {
            TidalSprite f = v.Studio.Art[key];
            float scale = Mathf.Min(box.width * ratio / f.Width, box.height * ratio / f.Height);
            v.Props.Color = Color.white;
            v.Props.Image(f, box.center.x - (f.Left + f.Width * .5f) * scale, box.center.y - (f.Top + f.Height * .5f) * scale, scale, scale);
        }

        internal static void DrawStudio(this TidalMapView v, float w, float h)
        {
            IslandStudio s = v.Studio;
            bool test = v.Controls.Dialog == TidalAction.Studio;
            float x = (w - Width) * .5f;
            float y = (h - Height) * .5f;
            TidalLayer l = v.Props;
            l.Fill(0, 0, w, h, Tint(0x08282a, 206));
            v.Button(new Rect(0, 0, w, h), TidalAction.Close);
            l.Box(new Rect(x, y, Width, Height), 0x102f32, 0xd9b16b, 2);
            v.Button(new Rect(x, y, Width, Height), TidalAction.Block);
            l.Border(new Rect(x + 6, y + 6, Width - 12, Height - 12), 1, Tint(0x547562));
            v.Picture("spark", new Rect(x + 20, y + 17, 43, 43));
            v.Label(test ? "海岛演练场" : "随身行囊", x + 69, y + 10, 220, 54, 32, Sand, Left);
            string tip = s.ConfirmStart ? "重新出发会清空本局物资、建筑和采集进度" :
                test ? "试装与动作预览   •   不消耗物资" : "装备、进食与制作   •   时间暂停";
            v.Label(tip, x + 274, y + 15, 485, 46, 19, s.ConfirmStart ? Gold : Sky, Left);
            if (!s.ConfirmStart) v.Chip(new Rect(x + 877, y + 18, 136, 39), test ? "打开行囊" : "动画测试", test ? TidalAction.Pack : TidalAction.Studio);
            if (!s.ConfirmStart) v.Chip(new Rect(x + 1024, y + 18, 202, 39), "返回群岛    Esc", TidalAction.Close);
            v.Sheet(new Rect(x + 20, y + 75, 253, 642));
            v.Sheet(new Rect(x + 856, y + 75, 379, 642));
            v.Roster(x + 37, y + 93, test);
            v.ControlsPanel(x + 288, y + 75, test);
            v.Catalog(x + 874, y + 93, test);

            if (s.ConfirmStart)
            {
                var block = new Rect(x, y, Width, Height);
                v.Button(block, TidalAction.Block);
                v.Chip(new Rect(x + 885, y + 17, 341, 42), $"确认以{s.Hero.Name}重新出发", TidalAction.ConfirmStart, 0, true);
                v.Chip(new Rect(x + 779, y + 17, 96, 42), "取消", TidalAction.Embark);
            }
        }

        private static void Roster(this TidalMapView v, float x, float y, bool test)
        {
            IslandStudio s = v.Studio;
            bool animal = s.Animal >= 0;
            IslandSurvivor p = v.Player;
            DRIslandHero hero = s.Hero;
            if (test)
            {
                v.Chip(new Rect(x, y, 105, 41), "人物", TidalAction.Characters, 0, !animal);
                v.Chip(new Rect(x + 110, y, 105, 41), "动物", TidalAction.Wildlife, 0, animal);
                int count = animal ? IslandWildlife.Count : Tables.Instance.DTIslandHero.DataList.Count;
                float step = animal ? 65 : 82;
                for (int i = 0; i < count; i++)
                {
                    DRIslandHero other = animal ? null : Tables.Instance.DTIslandHero.DataList[i];
                    bool selected = animal ? i == s.Animal : hero == other;
                    bool hover = v.Controls.HoverButton == v.Controls.Buttons.Count;
                    var r = new Rect(x, y + 55 + i * step, 215, step - 7);
                    v.Props.Box(r, selected ? 0x245f57 : hover ? 0xf6c375 : 0xfbe8b7, selected ? 0xa46d31 : 0xbc9558, selected ? 2 : 1);
                    if (animal)
                    {
                        v.Picture(IslandWildlife.Icon(i), new Rect(x + 3, r.y + 3, 66, r.height - 6), .94f);
                    }
                    else v.Studio.Portrait(v.Props, other.Id, x + 40, r.center.y + 4, .52f);
                    v.Label(animal ? IslandWildlife.Name(i) : other.Name, x + 80, r.y + (animal ? 1 : 5), 128, 32, 23, selected ? Sand : Ink, Left);
                    v.Label(animal ? IslandWildlife.Habitat(i) : other.Job, x + 80, r.y + (animal ? 30 : 34), 126, 25, 17, selected ? 0xc5e0bd : Brown, Left);
                    v.Button(r, animal ? TidalAction.Animal : TidalAction.Hero, i);
                }
                if (animal)
                {
                    v.Label("动物动作单独播放，切回人物可继续试装。", x + 4, y + 511, 207, 79, 18, Brown, Left);
                    return;
                }
                v.Label(hero.Trait, x + 3, y + 387, 209, 63, 18, Brown, Left);
                v.Label($"生命  {hero.Health}    饱食  {hero.Hunger}\n精神  {hero.Sanity}", x + 3, y + 452, 212, 68, 18, Ink, Left);
                v.Chip(new Rect(x, y + 544, 215, 46), "以此角色重新出发", TidalAction.Embark, size: 18);
            }
            else
            {
                s.Portrait(v.Props, hero.Id, x + 105, y + 89, 1.28f);
                v.Label($"{hero.Name}  •  {hero.Job}", x, y + 167, 217, 41, 25);
                v.Label(hero.Trait, x + 3, y + 212, 209, 79, 18, Brown, Left);
                v.Meter(x + 3, y + 304, "heart", "生命", p.Health, hero.Health, 0xb44a38);
                v.Meter(x + 3, y + 376, "meal", "饱食", p.Hunger, hero.Hunger, 0xb67727);
                v.Meter(x + 3, y + 448, "spirit", "精神", p.Sanity, hero.Sanity, 0x725486);
                v.Label($"第 {p.Climate.Day} 天   •   {IslandCalendar.PhaseName(p.Period())}", x, y + 544, 215, 42, 21, Rust);
            }
        }

        private static void Meter(this TidalMapView v, float x, float y, string icon, string name, float value, int limit, int color)
        {
            v.Picture(icon, new Rect(x, y, 34, 34), 1);
            v.Label($"{name}    {Mathf.CeilToInt(value)} / {limit}", x + 38, y, 181, 33, 19, Ink, Left);
            v.Props.Fill(x + 5, y + 40, 196, 7, Tint(0xc7a66f));
            v.Props.Fill(x + 5, y + 40, 196 * value / limit, 7, Tint(color));
        }

        private static void ControlsPanel(this TidalMapView v, float x, float y, bool test)
        {
            IslandStudio s = v.Studio;
            bool animal = s.Animal >= 0;
            bool dark = s.Animal is 4 or 6 || !animal && (test ? s.Costume : v.Player.Worn).Hand == IslandSurvivor.TorchId;
            v.Props.Tile(new Rect(x, y, 552, 423), s.Art[s.Animal is 4 or 5 ? "lagoon" : "stage"].UV);
            if (dark) v.Props.Fill(x, y, 552, 423, Tint(0x071729, 201));
            v.Props.Border(new Rect(x, y, 552, 423), 2, Tint(Gold));
            v.Label(animal ? IslandWildlife.Name(s.Animal) : s.Hero.Name, x + 134, y + 13, 284, 39, 27, dark ? Sand : Ocean);
            if (!test)
            {
                v.Label("当前穿戴", x, y + 444, 205, 36, 23, Sand, Left);
                v.Slots(x, y + 491, v.Player.Worn, 176);
                v.Label("点击穿戴栏卸下装备   •   选择右侧物品使用或制作", x, y + 577, 552, 47, 18, Sky);
                return;
            }
            int count = animal ? 4 : 8;
            int current = animal ? (int)s.WildlifePose : (int)s.Pose;
            for (int i = 0; i < count; i++)
            {
                float width = 560f / count;
                int pose = i == (int)IslandPose.Eat && s.Selected.Kind == "Remedy" ? (int)IslandPose.Treat : i;
                v.Chip(new Rect(x + width * i, y + 441, width - 8, 41), animal ? IslandWildlife.ActionName(s.Animal, pose) : PoseName(pose),
                    TidalAction.Pose, pose, current == pose, size: 18);
            }
            s.Timeline = new Rect(x + 5, y + 503, 542, 23);
            v.Button(s.Timeline, TidalAction.Timeline);
            v.Chip(new Rect(x, y + 543, 88, 43), s.Frozen ? "播放" : "暂停", TidalAction.StopMotion, selected: !s.Frozen);
            v.Chip(new Rect(x + 96, y + 543, 93, 43), "上一帧", TidalAction.Frame, -1);
            v.Chip(new Rect(x + 197, y + 543, 93, 43), "下一帧", TidalAction.Frame, 1);
            v.Chip(new Rect(x + 298, y + 543, 94, 43), $"{s.Rate():0.#} 倍", TidalAction.Speed);
            v.Chip(new Rect(x + 392 + 8, y + 543, 152, 43), "切换朝向", TidalAction.Mirror);
            v.Label("拖动进度条定位    •    空格播放    •    方向键逐帧", x, y + 597, 552, 34, 17, Sky);
        }

        private static void Slots(this TidalMapView v, float x, float y, IslandOutfit gear, float width)
        {
            for (int i = 0; i < 3; i++)
            {
                string id = i == 0 ? gear.Head : i == 1 ? gear.Body : gear.Hand;
                var box = new Rect(x + (width + 7) * i, y, width, 68);
                v.Props.Box(box, 0x235551, id != null ? Gold : 0x5e8d78, 1.5f);
                string name = i == 0 ? "头戴" : i == 1 ? "身体" : "手持";
                if (id == null) v.Label(name, box.x, y, width, 68, 18, Sky);
                else if (width < 130)
                {
                    v.Picture(id, new Rect(box.x, box.y + 2, width, 41), .98f);
                    v.Label(IslandSurvival.Gear(id).Name, box.x, y + 42, width, 23, 16, Sand);
                }
                else
                {
                    v.Picture(id, new Rect(box.x + 3, box.y + 2, 51, 63), .94f);
                    v.Label(IslandSurvival.Gear(id).Name, box.x + 51, y + 2, width - 54, 64, 19, Sand);
                }
                v.Button(box, TidalAction.EquipSlot, i);
            }
        }

        private static void Catalog(this TidalMapView v, float x, float y, bool test)
        {
            IslandStudio s = v.Studio;
            var gear = test ? s.Costume : v.Player.Worn;
            bool animal = s.Animal >= 0;
            var items = Tables.Instance.DTIslandItem.DataList;
            v.Label(test ? "装备与物品" : "背包与配方", x + 3, y, 200, 37, 25, Ink, Left);
            v.Label(test ? $"{items.Count} 种" : $"持有 {v.Player.Counts.Count} 种", x + 212, y + 4, 125, 29, 18, Brown, TextAlignmentOptions.Right);
            for (int i = 0; i < items.Count; i++)
            {
                DRIslandItem item = items[i];
                var r = new Rect(x + i % 8 * 43, y + 48 + i / 8 * 54, 40, 50);
                bool selected = item == s.Selected;
                bool equipped = !animal && gear.Wearing(item.Id);
                bool hover = v.Controls.HoverButton == v.Controls.Buttons.Count;
                int owned = v.Player.Quantity(item.Id);
                v.Props.Box(r, selected ? 0xffca61 : equipped ? 0xa5cca5 : hover ? 0xffec9e : !test && owned == 0 ? 0xd2ba90 : 0xffefc8,
                    selected ? Rust : equipped ? Accent : 0xa98552, selected ? 2.8f : 1.1f);
                v.Picture(item.Id, r, .86f);
                if (!test && owned > 0)
                {
                    v.Props.Fill(r.xMax - 21, r.yMax - 16, 21, 16, Tint(Ocean));
                    v.Label(owned.ToString(), r.xMax - 21, r.yMax - 17, 21, 17, 14, Sand);
                }
                if (equipped) v.Props.Fill(r.x + 3, r.y + 3, 7, 7, Tint(Accent));
                v.Button(r, TidalAction.SelectItem, i);
            }
            DRIslandItem it = s.Selected;
            v.Picture(it.Id, new Rect(x + 1, y + 278, 73, 77));
            v.Label(it.Name + "  •  " + it.Category(), x + 80, y + 271, 253, 38, 22, Ink, Left);
            string summary = it.Life > 0 ? $"耐久 {s.Hero.Capacity(it)}" : it.Kind == "Material" ? "制作原料" :
                it.Kind == "Building" ? "返回地图后按 J 建造" :
                $"生命 {it.Health:+#;-#;0}   饱食 {it.Hunger:+#;-#;0}   精神 {it.Sanity:+#;-#;0}";
            if (!test && v.Player.Durability.TryGetValue(it.Id, out float value))
                summary = $"耐久 {Mathf.CeilToInt(value)} / {s.Hero.Capacity(it)}";
            if (it.Armor > 0) summary += $"    减伤 {it.Armor}%";
            v.Label(summary, x + 80, y + 309, 260, 35, 16, Rust, Left);
            v.Label(it.Info, x + 5, y + 352, 332, 61, 18, Brown, Left);
            if (test)
            {
                if (animal)
                {
                    v.Label("动物不穿戴人物装备", x + 2, y + 453, 335, 34, 21, Rust);
                    v.Chip(new Rect(x + 47, y + 506, 245, 46), "切换到人物试装", TidalAction.Characters);
                    return;
                }
                v.Slots(x, y + 435, gear, 109);
                v.Chip(new Rect(x, y + 536, 174, 44), it.Life > 0 ? gear.Wearing(it.Id) ? "卸下此件" : "试穿此件" : "预览动作", TidalAction.Use);
                v.Chip(new Rect(x + 184, y + 536, 153, 44), "全部卸下", TidalAction.Undress);
                return;
            }
            string recipe = "采集或拾取获得";
            if (it.Cost.Count > 0)
            {
                recipe = "配方";
                foreach (var pair in it.Cost)
                {
                    recipe += $"  {IslandSurvival.Gear(pair.Key).Name} {v.Player.Quantity(pair.Key)}/{pair.Value}";
                }
            }
            v.Label(recipe, x + 4, y + 415, 332, 63, 17, Ocean, Left);
            bool use = v.Player.Quantity(it.Id) > 0 && it.Kind != "Material";
            v.Chip(new Rect(x + 2, y + 492, 158, 47), it.Life > 0 ? gear.Wearing(it.Id) ? "卸下" : "装备" : it.Kind == "Building" ? "去建造" : it.Kind == "Food" ? "食用" : "使用",
                TidalAction.Use, 0, use, use);
            v.Chip(new Rect(x + 173, y + 492, 163, 47), "制作一件", TidalAction.Make, 0, false, v.Player.CanCraft(it));
            v.Label(s.Message ?? "材料数量显示为持有量 / 需要量", x, y + 550, 337, 41, 18, Rust);
        }

        internal static void DrawStage(this TidalMapView v)
        {
            IslandStudio s = v.Studio;
            TidalLayer layer = v.Stage;
            layer.Begin(v.UiScale);
            if (v.InStudio())
            {
                float x = v.Width / v.UiScale * .5f - Width * .5f + 564;
                float y = v.Height / v.UiScale * .5f - Height * .5f + 75;
                float phase = Mathf.Clamp01(s.Clock / s.Length());
                bool test = v.Controls.Dialog == TidalAction.Studio;
                if (s.Animal >= 0)
                {
                    v.DrawWildlife(phase, x, y + 352, 1.48f, s.Facing, s.Animal, s.WildlifePose);
                }
                else
                {
                    var gear = test ? s.Costume : v.Player.Worn;
                    string prop = test ? s.Pose switch
                    {
                        IslandPose.Eat => s.Selected.Kind == "Food" ? s.Selected.Id : "berry",
                        IslandPose.Treat => s.Selected.Id,
                        IslandPose.Gather => s.Selected.Life == 0 ? s.Selected.Id : "twig",
                        _ => null
                    } : v.Player.ActionItem;
                    float center = gear.Hand == "spear" ? 32 : 14;
                    v.Studio.DrawHero(layer, s.Hero, gear, s.Pose, phase, x - center * s.Facing, y + 362, 1.34f, s.Facing, prop, s.Clock);
                }
                if (test)
                {
                    Rect r = s.Timeline;
                    float offset = r.width * phase;
                    layer.Fill(r.x, r.y + 9, r.width, 5, Tint(0x42736b));
                    layer.Fill(r.x, r.y + 9, offset, 5, Tint(Gold));
                    layer.Fill(r.x + offset - 3, r.y + 1, 6, 21, Tint(Sand));
                }
            }
            layer.End();
        }

        internal static void SurvivalHud(this TidalMapView v, float w, float h)
        {
            IslandSurvivor p = v.Player;
            float x = w - 658;
            var box = new Rect(x, 25, 327, 42);
            v.Props.Box(box, Ocean, 0xc99558, 1.6f);
            v.Picture("heart", new Rect(x + 4, 30, 32, 32), 1);
            v.Picture("meal", new Rect(x + 82, 30, 32, 32), 1);
            v.Picture("spirit", new Rect(x + 160, 30, 32, 32), 1);
            v.Label(Mathf.CeilToInt(p.Health).ToString(), x + 33, 26, 44, 38, 19, Sand);
            v.Label(Mathf.CeilToInt(p.Hunger).ToString(), x + 111, 26, 44, 38, 19, Sand);
            v.Label(Mathf.CeilToInt(p.Sanity).ToString(), x + 188, 26, 44, 38, 19, Sand);
            v.Label($"{p.Climate.Day}日 {IslandCalendar.PhaseName(p.Period())}", x + 235, 26, 87, 38, 17, Gold);
            v.Button(box, TidalAction.Pack);
            v.Pill(new Rect(315, 23, 228, 47), p.Survival ? "控制器 C   •   生存开启" : "控制器 C   •   自由模式", TidalAction.Controller);
            v.CalendarBadge();
            v.StickHitbox();
            x = w * .5f - 348;
            SurvivalButtons(v, x, h - 70);
            var c = v.Controller;
            if (c.Inside > 0)
            {
                float top = p.Climate.Speed > 1 ? 181 : 150;
                v.Hud.Fill(318, top, 202, 36, Tint(Deep, 221));
                v.Label($"室内   •   {c.Inside} 格 · 遮雨", 318, top - 1, 202, 36, 17, Cream);
            }
            if (v.Controls.Notice != null || v.Controls.Ecology || v.Zoom <= .25f || v.Controls.Paused) return;
            bool nearby = p.Site.Fires.TryGetValue(c.NearFire, out var fire);
            bool offer = !nearby && p.Period() != IslandPhase.Day && IslandSurvival.Gear(p.Worn.Hand).HandRange() == 0 &&
                !p.Site.Firelit(p.Position);
            float center = w * .5f;
            if (c.NearDoor >= 0)
            {
                string text = p.Site.Blocks[c.NearDoor] == IslandBlock.OpenDoor ? "关门   Q" : "开门   Q";
                float shift = nearby ? (p.Survival ? 214 : 91) : offer ? 114 : 0;
                v.Pill(new Rect(center - 79 - shift, h - 129, 158, 46), text, TidalAction.ToggleDoor, c.NearDoor);
                center += 84;
            }
            if (nearby)
            {
                string label = fire.Burning ? "熄灭篝火  L" : fire.Fuel > 0 ? "点燃篝火  L" : "添柴点火  L";
                float left = center - (p.Survival ? 210 : 86);
                v.Pill(new Rect(left, h - 129, 172, 46), label, TidalAction.Campfire, c.NearFire);
                if (p.Survival)
                {
                    var rect = new Rect(left + 180, h - 129, 235, 46);
                    v.Chip(rect, $"添柴  V   •   剩 {Mathf.CeilToInt(fire.Fuel)} 秒", TidalAction.FeedFire, c.NearFire);
                    v.Props.Fill(rect.x + 2, rect.yMax - 5, (rect.width - 4) * fire.Fuel / IslandCampfire.Capacity, 3, Tint(Gold));
                }
            }
            else if (offer)
            {
                bool ready = p.Quantity(IslandSite.FireId) > 0;
                v.Pill(new Rect(center - 105, h - 129, 210, 46), ready ? "放置篝火   L" : "打开行囊制灯   B",
                    ready ? TidalAction.Campfire : TidalAction.Pack, -1);
            }
        }

        private static void SurvivalButtons(TidalMapView v, float x, float y)
        {
            v.Pill(new Rect(x, y, 134, 47), "行囊  B", TidalAction.Pack);
            v.Pill(new Rect(x + 143, y, 145, 47), "演练场  T", TidalAction.Studio);
            v.Pill(new Rect(x + 297, y, 129, 47), "建造  J", TidalAction.Construction);
            var p = v.Player;
            const string id = IslandSurvivor.TorchId;
            bool held = p.Worn.Hand == id;
            string title = held ? "收火把 R" : p.Quantity(id) > 0 ? "举火把 R" : "制火把 R";
            var button = new Rect(x + 435, y, 136, 47);
            v.Pill(button, title, TidalAction.Torch);
            if (held && p.Survival && p.Durability.TryGetValue(id, out float left))
                v.Props.Fill(button.x + 21, button.yMax - 8, 94 * left / IslandSurvival.Gear(id).Life, 3, Tint(Gold));
            v.Pill(new Rect(x + 580, y, 116, 47), "找角色", TidalAction.Locate);
        }
    }
}
