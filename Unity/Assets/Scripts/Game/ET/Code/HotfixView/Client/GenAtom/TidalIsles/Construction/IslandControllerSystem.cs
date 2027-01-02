using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using static ET.Client.TidalHudGraphics;

namespace ET.Client
{
    public static class IslandControllerSystem
    {
        private const float StickRadius = 54;

        private static Vector2 StickCenter(TidalMapView v) => new Vector2(121, v.Height / v.UiScale - 274);

        internal static void ReleaseStick(this TidalMapView v)
        {
            IslandController c = v.Controller;
            c.Stick = Vector2.zero;
            c.Holding = false;
            v.Controls.Pressed = false;
            c.Move = default;
            v.DrawStick();
        }

        internal static void DragStick(this TidalMapView v, Vector2 screen, bool up)
        {
            if (up)
            {
                v.Controls.Pressed = false;
                v.ReleaseStick();
                return;
            }
            IslandController c = v.Controller;
            c.Holding = true;
            c.Stick = Vector2.ClampMagnitude((screen / v.UiScale - StickCenter(v)) / StickRadius, 1);
            v.DrawStick();
        }

        internal static void DrawStick(this TidalMapView v)
        {
            var layer = v.Joystick;
            IslandController c = v.Controller;
            TidalControls ui = v.Controls;
            layer.Begin(v.UiScale);
            if (!v.Loading && v.World != null && c.ShowStick && !c.Building && !ui.Paused && !ui.Hidden &&
                !ui.Ecology && ui.Dialog == TidalAction.None && v.Zoom > .25f)
            {
                Vector2 center = StickCenter(v);
                layer.Color = Tint(0xffffff, (byte)(c.Holding ? 255 : 195));
                layer.Image(v.Studio.Art["stick.base"], center.x, center.y);
                Vector2 knob = center + c.Stick * 40;
                layer.Image(v.Studio.Art["stick.knob"], knob.x, knob.y);
            }
            layer.End();
        }

        internal static void StickHitbox(this TidalMapView v)
        {
            if (!v.Controller.ShowStick || v.Controls.Ecology || v.Controls.Paused || v.Zoom <= .25f) return;
            Vector2 at = StickCenter(v);
            v.Button(new Rect(at.x - 61, at.y - 61, 122, 122), TidalAction.Stick);
        }

        internal static void ReadMovement(this TidalMapView v)
        {
            IslandController c = v.Controller;
            c.Move = default;
            c.Run = false;
            if (c.Holding && (!Application.isFocused || v.Controls.Hidden || v.Controls.Ecology || v.Zoom <= .25f))
                v.ReleaseStick();
            if (v.Controls.Dialog != TidalAction.None || v.Controls.Paused || c.Building)
            {
                if (c.Holding) v.ReleaseStick();
                return;
            }
            var kb = Keyboard.current;
            if (kb != null && !kb.ctrlKey.isPressed && !kb.altKey.isPressed)
            {
                c.Move.x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                c.Move.y = (kb.sKey.isPressed ? 1 : 0) - (kb.wKey.isPressed ? 1 : 0);
                c.Run = kb.shiftKey.isPressed;
            }
            var pad = Gamepad.current;
            if (pad != null && math.lengthsq(c.Move) == 0)
            {
                Vector2 analog = pad.leftStick.ReadValue();
                if (analog.sqrMagnitude < .01f) analog = pad.dpad.ReadValue();
                c.Move = new float2(analog.x, -analog.y);
                c.Run = pad.rightTrigger.isPressed || pad.leftStickButton.isPressed;
            }
            if (c.Holding)
            {
                c.Move = c.Stick.sqrMagnitude < .02f ? default : new float2(c.Stick.x, c.Stick.y);
                c.Run = c.Stick.sqrMagnitude > .69f;
            }
        }

        internal static void RefreshContext(this TidalMapView v)
        {
            var c = v.Controller;
            int selected = v.Controls.Chosen;
            if (selected >= 0 && v.Player.Climate.Phase == IslandPhase.Night &&
                v.World.Items[selected].Kind != TidalKind.Jelly &&
                !IslandLightingSystem.LitPoint(v.Player, v.Player.Site.Centers[selected]))
            {
                v.Controls.Chosen = -1;
                v.HudDirty = v.MotionDirty = true;
            }
            int near = v.Player.NearestDoor();
            int fire = v.Player.NearestFire();
            int cell = IslandCollision.Cell(v.Player.Position);
            int area = cell < 0 ? 0 : v.Player.Site.Areas[cell];
            if (c.Inside == area && c.NearDoor == near && c.NearFire == fire) return;
            c.Inside = area;
            c.NearDoor = near;
            c.NearFire = fire;
            v.HudDirty = v.MotionDirty = true;
        }

        internal static void DoorAction(this TidalMapView v, int key)
        {
            if (v.Controller.Building || v.Controls.Dialog != TidalAction.None) return;
            string error = v.Player.ToggleDoor(key);
            if (error != null)
            {
                v.Notify(error);
                return;
            }
            v.Controls.Chosen = -1;
            v.Controls.Notice = null;
            v.HudDirty = v.MotionDirty = v.CameraDirty = true;
        }

        internal static void ControllerPanel(this TidalMapView v, float w, float h)
        {
            v.Hud.Fill(0, 0, w, h, Tint(0x102327, 143));
            v.Button(new Rect(0, 0, w, h), TidalAction.Close);
            var card = new Rect(w / 2 - 283, h / 2 - 237, 566, 474);
            v.Paper(card);
            v.CloseButton(card);
            float x = card.x + 42, y = card.y + 26;
            var c = v.Controller;
            v.Label("控制器与生存", x, y, 482, 48, 33);
            v.Hud.Fill(x, y + 61, 482, 1.5f, Tint(Brown, 148));
            v.Label("生存判定", x, y + 79, 145, 45, 24, Ink, TMPro.TextAlignmentOptions.Left);
            v.Pill(new Rect(x + 258, y + 77, 223, 46), c.Survival ? "已开启  ·  点击关闭" : "已关闭  ·  点击开启", TidalAction.SurvivalSwitch);
            v.Label(c.Survival ? "会消耗饱食和精神，生命归零时需重开。" : "自由探索，不会饥饿、受伤或死亡，昼夜照常交替。",
                x, y + 130, 485, 45, 18, Brown, TMPro.TextAlignmentOptions.Left);
            v.Label("屏幕摇杆", x, y + 184, 145, 45, 24, Ink, TMPro.TextAlignmentOptions.Left);
            v.Pill(new Rect(x + 258, y + 183, 223, 46), c.ShowStick ? "显示中  ·  点击隐藏" : "已隐藏  ·  点击显示", TidalAction.StickSwitch);
            v.Label("摇杆、WASD 或手柄移动，Shift 或右扳机奔跑。Q 或 A 键开关门。L 或右肩键生火、熄火，V 或左肩键添柴。",
                x, y + 244, 481, 81, 19, Brown, TMPro.TextAlignmentOptions.TopLeft);
            v.Hud.Fill(x, y + 326, 482, 1.5f, Tint(Brown, 116));
            v.Label(Gamepad.current != null ? "手柄 A 切换生存，X 切换摇杆，B 返回。" :
                "设置在本次运行中保留，切换不会重置背包或房屋。", x, y + 333, 480, 38, 17, Red);
            v.Pill(new Rect(w / 2 - 100, y + 378, 200, 46), "返回群岛   Esc", TidalAction.Close);
        }
    }
}
