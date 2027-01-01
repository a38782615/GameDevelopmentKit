using TMPro;
using UnityEngine;

namespace ET.Client
{
    public static class TidalHudGraphics
    {
        internal const int Ink = 0x362719;
        internal const int Brown = 0x76512d;
        internal const int Cream = 0xffedbe;
        internal const int Red = 0x963a20;
        internal const int Deep = 0x233e35;

        internal static Color32 Tint(int hex, byte alpha = 255) =>
            new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, alpha);

        internal static void Notify(this TidalMapView view, string message)
        {
            view.Controls.Notice = message;
            view.Controls.NoticeUntil = UnityEngine.Time.unscaledTime + 3;
            view.HudDirty = true;
        }

        internal static void Paper(this TidalMapView view, Rect rect)
        {
            TidalLayer layer = view.Hud;
            Vector4 uv = view.Sprites["paper"][0].UV;
            layer.Color = Tint(0x1c180f, 105);
            var shade = new Rect(rect.x + 2, rect.y + 4, rect.width, rect.height);
            TidalSprite paper = view.Sprites["paper"][0];
            layer.Image(paper, shade.center.x, shade.center.y, shade.width / paper.Width, shade.height / paper.Height);
            layer.Tile(rect, uv);
            view.Button(rect, TidalAction.Block);
        }

        internal static void Icon(this TidalMapView view, string id, float x, float y, float scale = 1, int color = Cream)
        {
            view.Hud.Color = Tint(color);
            view.Hud.Image(view.Sprites[id][0], x, y, scale, scale);
        }

        internal static void Skin(this TidalMapView view, Rect rect, bool active, bool disc = false)
        {
            TidalSprite frame = view.Sprites[disc ? "disc" : "pill"][active ? 1 : 0];
            view.Hud.Tile(rect, frame.UV);
        }

        internal static void Disc(this TidalMapView view, float x, float y, string icon, TidalAction action, bool active = false)
        {
            var rect = new Rect(x - 23, y - 23, 46, 46);
            view.Skin(rect, active || view.Controls.HoverButton == view.Controls.Buttons.Count, true);
            view.Icon(icon, x, y - 1);
            view.Button(rect, action);
        }

        internal static void Button(this TidalMapView view, Rect rect, TidalAction action, int index = 0)
        {
            view.Controls.Buttons.Add(new TidalHotspot { Rect = rect, Action = action, Index = index });
        }

        internal static void Pill(this TidalMapView view, Rect rect, string text, TidalAction action, int index = 0)
        {
            view.Skin(rect, view.Controls.HoverButton == view.Controls.Buttons.Count);
            view.Label(text, rect.x, rect.y - 1, rect.width, rect.height, 21, Cream);
            view.Button(rect, action, index);
        }

        internal static void CloseButton(this TidalMapView view, Rect rect)
        {
            view.Icon("i-x", rect.xMax - 33, rect.y + 36, .91f, Red);
            view.Button(new Rect(rect.xMax - 52, rect.y + 16, 38, 40), TidalAction.Close);
        }

        private static TextMeshProUGUI CreateLabel(this TidalMapView view, string name)
        {
            RectTransform rect = TidalMeshSystem.Rect(name, view.Root);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = view.Font;
            label.fontSharedMaterial = view.Font.material;
            label.raycastTarget = false;
            label.richText = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        internal static void Label(this TidalMapView view, string text, float x, float y, float w, float h, float size,
            int color = Ink, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            TidalControls ui = view.Controls;
            if (ui.LabelCount == ui.Labels.Count) ui.Labels.Add(view.CreateLabel($"Caption {ui.LabelCount}"));
            TextMeshProUGUI label = ui.Labels[ui.LabelCount++];
            if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
            float s = view.UiScale;
            label.rectTransform.anchoredPosition = new Vector2(x * s, -y * s);
            label.rectTransform.sizeDelta = new Vector2(w * s, h * s);
            label.fontSize = size * s;
            label.alignment = alignment;
            label.color = Tint(color);
            label.text = text;
        }

        internal static void Tooltip(this TidalMapView view)
        {
            TidalControls ui = view.Controls;
            bool visible = !ui.Hidden && !view.Loading && !ui.Dragging && ui.Dialog == TidalAction.None &&
                           ui.HoverButton < 0 && (ui.Hovered >= 0 || (ui.Ecology && ui.HoverZone >= 0));
            if (!visible)
            {
                if (ui.Tooltip != null && ui.Tooltip.transform.parent.gameObject.activeSelf)
                    ui.Tooltip.transform.parent.gameObject.SetActive(false);
                return;
            }
            if (ui.Tooltip == null)
            {
                var box = TidalMeshSystem.Rect("Tooltip paper", view.Root).gameObject.AddComponent<UnityEngine.UI.Image>();
                ui.Tooltip = view.CreateLabel("Tooltip");
                box.raycastTarget = false;
                box.color = Tint(Deep, 235);
                RectTransform text = ui.Tooltip.rectTransform;
                text.SetParent(box.rectTransform, false);
                box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = Vector2.up;
                text.anchorMin = Vector2.zero;
                text.anchorMax = Vector2.one;
                text.offsetMin = text.offsetMax = Vector2.zero;
                ui.Tooltip.alignment = TextAlignmentOptions.Center;
                ui.Tooltip.color = Tint(Cream);
            }
            RectTransform root = (RectTransform)ui.Tooltip.rectTransform.parent;
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (root.GetSiblingIndex() != view.Root.childCount - 1) root.SetAsLastSibling();
            float s = view.UiScale;
            float w = ui.Hovered < 0 ? 92 : 176;
            root.sizeDelta = new Vector2(w * s, 35 * s);
            root.anchoredPosition = new Vector2(Mathf.Min(ui.Pointer.x + 15 * s, view.Width - (w + 8) * s),
                -Mathf.Max(6 * s, ui.Pointer.y - 46 * s));
            ui.Tooltip.fontSize = 19 * s;
            if (ui.TooltipItem == ui.Hovered && ui.TooltipZone == ui.HoverZone) return;
            ui.TooltipItem = ui.Hovered;
            ui.TooltipZone = ui.HoverZone;
            if (ui.Hovered >= 0)
            {
                TidalItem item = view.World.Items[ui.Hovered];
                ui.Tooltip.text = $"{view.Config.Species[(int)item.Kind].Name} • {view.Config.Zones[item.Zone].Name}";
            }
            else ui.Tooltip.text = view.Config.Zones[ui.HoverZone].Name;
        }
    }
}
