using System;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ET.Client
{
    public static class TidalInputSystem
    {
        internal static void ReadInput(this TidalMapView view, float dt)
        {
            TidalControls ui = view.Controls;
            if (ui.Notice != null && UnityEngine.Time.unscaledTime > ui.NoticeUntil)
            {
                ui.Notice = null;
                view.HudDirty = true;
            }
            view.PadActions();
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && !keyboard.ctrlKey.isPressed && !keyboard.altKey.isPressed)
            {
                view.Keys(keyboard, dt);
            }

            Touchscreen screen = Touchscreen.current;
            if (screen != null && (screen.primaryTouch.press.isPressed || screen.primaryTouch.press.wasReleasedThisFrame))
            {
                int count = 0;
                Vector2 first = default, second = default;
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed) continue;
                    if (count++ == 0) first = touch.position.ReadValue();
                    else
                    {
                        second = touch.position.ReadValue();
                        break;
                    }
                }
                if (count > 1 && ui.Dialog == TidalAction.None)
                {
                    float distance = Mathf.Max(2, Vector2.Distance(first, second));
                    Vector2 center = (first + second) * .5f;
                    var point = new Vector2(center.x, view.Height - center.y);
                    if (ui.Pinch > 0)
                    {
                        Vector2 move = (ui.Last - point) / view.Scale();
                        view.Go(view.X + move.x, view.Y + move.y, view.Zoom);
                        view.ZoomAt(point, distance / ui.Pinch);
                    }
                    ui.Last = point;
                    if (view.Controller.Holding) view.ReleaseStick();
                    view.Controller.Drawing = false;
                    ui.Pinch = distance;
                    ui.Pressed = ui.Dragging = false;
                    return;
                }
                ui.Pinch = 0;
                var primary = screen.primaryTouch;
                view.Pointer(primary.position.ReadValue(), primary.press.wasPressedThisFrame, primary.press.wasReleasedThisFrame, 0, true);
                return;
            }
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                if (view.Controller.Holding) view.ReleaseStick();
                return;
            }
            if (view.Controller.Building && mouse.rightButton.isPressed)
            {
                Vector2 move = mouse.delta.ReadValue() / view.Scale();
                view.Go(view.X - move.x, view.Y + move.y, view.Zoom);
                view.Controller.Drawing = ui.Pressed = false;
                return;
            }
            if (view.Controller.Holding && !mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame)
                view.ReleaseStick();
            view.Pointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame,
                mouse.scroll.ReadValue().y, false);
        }

        private static void PadActions(this TidalMapView v)
        {
            var pad = Gamepad.current;
            if (pad == null) return;
            var dialog = v.Controls.Dialog;
            if (dialog == TidalAction.Revive)
            {
                if (pad.buttonSouth.wasPressedThisFrame) v.Act(TidalAction.Revive);
                return;
            }
            if (pad.buttonEast.wasPressedThisFrame)
            {
                v.Act(TidalAction.Close);
                return;
            }
            if (dialog == TidalAction.Controller)
            {
                if (pad.buttonSouth.wasPressedThisFrame) v.Act(TidalAction.SurvivalSwitch);
                else if (pad.buttonWest.wasPressedThisFrame) v.Act(TidalAction.StickSwitch);
                else if (pad.startButton.wasPressedThisFrame) v.Act(TidalAction.Close);
                return;
            }
            if (dialog == TidalAction.Calendar)
            {
                v.CalendarPad(pad);
                return;
            }
            if (dialog != TidalAction.None) return;
            if (v.Controller.Building)
            {
                if (pad.buttonSouth.wasPressedThisFrame) v.Act(TidalAction.Place);
                else if (pad.buttonWest.wasPressedThisFrame) v.Act(TidalAction.Rotate);
                else if (pad.buttonNorth.wasPressedThisFrame) v.Act(TidalAction.Plot);
                else if (pad.rightShoulder.wasPressedThisFrame) v.Act(TidalAction.Tool, ((int)v.Controller.Tool + 1) % 5);
                else if (pad.leftShoulder.wasPressedThisFrame) v.Act(TidalAction.Tool, ((int)v.Controller.Tool + 4) % 5);
                else
                {
                    int x = (pad.dpad.right.wasPressedThisFrame ? 1 : 0) - (pad.dpad.left.wasPressedThisFrame ? 1 : 0);
                    int y = (pad.dpad.down.wasPressedThisFrame ? 1 : 0) - (pad.dpad.up.wasPressedThisFrame ? 1 : 0);
                    if (x != 0 || y != 0) v.ShiftPlan(x, y);
                }
                return;
            }
            if (pad.selectButton.wasPressedThisFrame) v.Act(TidalAction.Calendar);
            else if (pad.startButton.wasPressedThisFrame) v.Act(TidalAction.Controller);
            else if (pad.buttonNorth.wasPressedThisFrame) v.Act(TidalAction.Construction);
            else if (pad.buttonWest.wasPressedThisFrame) v.Act(TidalAction.Pack);
            else if (pad.rightStickButton.wasPressedThisFrame) v.Act(TidalAction.Torch);
            else if (pad.rightShoulder.wasPressedThisFrame) v.Act(TidalAction.Campfire, -1);
            else if (pad.leftShoulder.wasPressedThisFrame) v.Act(TidalAction.FeedFire, -1);
            else if (pad.buttonSouth.wasPressedThisFrame) v.Act(TidalAction.ToggleDoor, v.Player.NearestDoor());
        }

        private static void Keys(this TidalMapView view, Keyboard keys, float dt)
        {
            TidalControls ui = view.Controls;
            if (view.Controller.Building)
            {
                view.BuildingKeys(keys, dt);
                return;
            }
            if (ui.Dialog == TidalAction.Revive) return;
            if (keys.kKey.wasPressedThisFrame && (ui.Dialog == TidalAction.None || ui.Dialog == TidalAction.Calendar))
            {
                view.Act(ui.Dialog == TidalAction.None ? TidalAction.Calendar : TidalAction.Close);
                return;
            }
            if (keys.cKey.wasPressedThisFrame && (ui.Dialog == TidalAction.None || ui.Dialog == TidalAction.Controller))
            {
                view.Act(ui.Dialog == TidalAction.None ? TidalAction.Controller : TidalAction.Close);
                return;
            }
            if (ui.Dialog != TidalAction.None)
            {
                if (keys.escapeKey.wasPressedThisFrame)
                {
                    view.Act(view.InStudio() && view.Studio.ConfirmStart ? TidalAction.Embark : TidalAction.Close);
                    return;
                }
                if (view.InStudio())
                {
                    if (view.Studio.ConfirmStart) return;
                    if (keys.bKey.wasPressedThisFrame) view.Act(ui.Dialog == TidalAction.Pack ? TidalAction.Close : TidalAction.Pack);
                    else if (keys.tKey.wasPressedThisFrame) view.Act(ui.Dialog == TidalAction.Studio ? TidalAction.Close : TidalAction.Studio);
                    else view.StudioKeys(keys);
                    return;
                }
                if (ui.Dialog != TidalAction.Seed) return;
                for (int n = 0; n <= 9; n++)
                {
                    Key digit = n == 0 ? Key.Digit0 : (Key)((int)Key.Digit1 + n - 1);
                    Key pad = n == 0 ? Key.Numpad0 : (Key)((int)Key.Numpad1 + n - 1);
                    if (!keys[digit].wasPressedThisFrame && !keys[pad].wasPressedThisFrame) continue;
                    if (ui.ReplaceSeed) ui.SeedText = string.Empty;
                    ui.ReplaceSeed = false;
                    if (ui.SeedText.Length < 9) ui.SeedText = $"{ui.SeedText}{n}";
                    view.HudDirty = true;
                }
                if (keys.backspaceKey.wasPressedThisFrame || keys.deleteKey.wasPressedThisFrame)
                {
                    ui.SeedText = ui.ReplaceSeed || ui.SeedText.Length == 0 ? string.Empty : ui.SeedText.Substring(0, ui.SeedText.Length - 1);
                    ui.ReplaceSeed = false;
                    view.HudDirty = true;
                }
                if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) view.Act(TidalAction.Build);
                return;
            }
            if (keys.jKey.wasPressedThisFrame)
            {
                view.Act(TidalAction.Construction);
                return;
            }
            if (keys.qKey.wasPressedThisFrame) view.Act(TidalAction.ToggleDoor, view.Player.NearestDoor());
            if (keys.lKey.wasPressedThisFrame) view.Act(TidalAction.Campfire, -1);
            if (keys.rKey.wasPressedThisFrame) view.Act(TidalAction.Torch);
            if (keys.vKey.wasPressedThisFrame) view.Act(TidalAction.FeedFire, -1);
            if (keys.gKey.wasPressedThisFrame || (ui.Hidden && keys.escapeKey.wasPressedThisFrame))
            {
                ui.Hidden = !ui.Hidden;
                ui.Hovered = ui.Chosen = -1;
                view.MotionDirty = view.HudDirty = true;
            }
            else if (keys.escapeKey.wasPressedThisFrame) view.Act(TidalAction.Close);
            if (keys.bKey.wasPressedThisFrame || keys.tKey.wasPressedThisFrame)
            {
                view.OpenStudio(keys.tKey.wasPressedThisFrame);
                return;
            }
            if (keys.spaceKey.wasPressedThisFrame) view.Act(TidalAction.Pause);
            if (keys.mKey.wasPressedThisFrame) view.Act(TidalAction.Overview);
            if (keys.hKey.wasPressedThisFrame) view.Act(TidalAction.Home);
            if (keys.eKey.wasPressedThisFrame) view.Act(TidalAction.Ecology);
            if (keys.fKey.wasPressedThisFrame) view.Act(TidalAction.Full);
            if (keys.slashKey.wasPressedThisFrame) view.Act(TidalAction.Guide);
            if (keys.equalsKey.wasPressedThisFrame || keys.numpadPlusKey.wasPressedThisFrame) view.Act(TidalAction.ZoomIn);
            if (keys.minusKey.wasPressedThisFrame || keys.numpadMinusKey.wasPressedThisFrame) view.Act(TidalAction.ZoomOut);
            int dx = (keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0);
            int dy = (keys.downArrowKey.isPressed ? 1 : 0) - (keys.upArrowKey.isPressed ? 1 : 0);
            float step = 680 * dt / view.Zoom;
            if (dx != 0 || dy != 0) view.Go(view.X + dx * step, view.Y + dy * step, view.Zoom);
        }

        private static void Pointer(this TidalMapView view, Vector2 raw, bool down, bool up, float wheel, bool touch)
        {
            TidalControls ui = view.Controls;
            Vector2 p = new Vector2(raw.x, view.Height - raw.y);
            if (!touch && view.Controller.Building && view.Controller.Tool != IslandTool.Cottage &&
                !view.Controller.Drawing && (p - ui.Pointer).sqrMagnitude > 0)
                view.Controller.FixedPreview = false;
            ui.Pointer = p;
            bool inside = p.x >= 0 && p.x < view.Width && p.y >= 0 && p.y < view.Height;
            int button = -1;
            if (inside && (!ui.Hidden || ui.Dialog != TidalAction.None))
            {
                for (int i = ui.Buttons.Count - 1; i >= 0; i--)
                {
                    if (!ui.Buttons[i].Rect.Contains(p / view.UiScale)) continue;
                    button = i;
                    break;
                }
            }
            if (ui.HoverButton != button)
            {
                ui.HoverButton = button;
                view.HudDirty = true;
            }
            if (down && inside)
            {
                ui.Pressed = true;
                ui.Dragging = false;
                ui.Start = ui.Last = p;
                ui.PressButton = button;
                view.Studio.DragTimeline = button >= 0 && ui.Buttons[button].Action == TidalAction.Timeline;
            }
            if (view.Controller.Holding || down && button >= 0 && ui.Buttons[button].Action == TidalAction.Stick)
            {
                view.DragStick(p, up);
                return;
            }
            if (ui.Pressed && view.Studio.DragTimeline && view.InStudio())
            {
                view.Seek(p.x / view.UiScale);
                if (up)
                {
                    ui.Pressed = view.Studio.DragTimeline = false;
                    view.HudDirty = true;
                }
                return;
            }
            if (inside && wheel != 0 && button < 0 && ui.Dialog == TidalAction.None)
                view.ZoomAt(p, Mathf.Exp(Mathf.Clamp(wheel, -240, 240) * .0016f));
            if (view.Controller.Building && (view.Controller.Drawing || !ui.Pressed || ui.PressButton < 0))
            {
                view.PlanPointer(p, down, up, inside && button < 0, touch);
                return;
            }
            if (ui.Pressed && ui.PressButton < 0 && ui.Dialog == TidalAction.None)
            {
                if ((p - ui.Start).sqrMagnitude > 16) ui.Dragging = true;
                if (ui.Dragging && ui.Last != p)
                {
                    Vector2 delta = (ui.Last - p) / view.Scale();
                    view.Go(view.X + delta.x, view.Y + delta.y, view.Zoom);
                }
                ui.Last = p;
            }
            if (up && ui.Pressed)
            {
                ui.Pressed = false;
                if (!ui.Dragging && inside && button == ui.PressButton)
                {
                    if (button >= 0)
                    {
                        TidalHotspot target = ui.Buttons[button];
                        view.Act(target.Action, target.Index);
                    }
                    else if (ui.Dialog == TidalAction.None)
                    {
                        Vector2 world = view.Position(p);
                        if (view.Zoom <= .25f)
                        {
                            view.Go(world.x, world.y, .85f);
                            ui.BeforeOverview = default;
                        }
                        else if (!ui.Hidden)
                        {
                            bool lit = view.Illuminated(world);
                            int chosen = view.Hit(world, lit);
                            int key = view.HitStructure(world, chosen);
                            if (!lit && key != view.Controller.NearDoor && key != view.Controller.NearFire && !view.LitDoor(key)) key = -1;
                            ui.Chosen = key < 0 ? chosen : -1;
                            if (key >= 0 && view.Player.Site.Fires.ContainsKey(key)) view.FireAction(key, false);
                            else if (key >= 0 && view.Player.Site.Blocks[key].Door()) view.DoorAction(key);
                            else if (key >= 0) view.Notify("砖墙  •  按 J 可改装木门或拆除");
                            else if (chosen < 0 && !ui.Ecology) view.Travel(world);
                            view.HudDirty = view.MotionDirty = true;
                        }
                    }
                }
                ui.Dragging = false;
            }
            int next = -1;
            int door = -1;
            ui.HoverZone = -1;
            if (inside && !touch && button < 0 && !ui.Dragging && !ui.Hidden && !view.Controller.Building && ui.Dialog == TidalAction.None && !view.CameraDirty)
            {
                Vector2 world = view.Position(p);
                bool lit = view.Illuminated(world);
                next = view.Hit(world, lit);
                int key = view.HitStructure(world, next);
                if (key >= 0)
                {
                    next = -1;
                    if (view.Player.Site.Blocks[key].Door() && (lit || view.LitDoor(key))) door = key;
                }
                if (lit && ui.Ecology && Mathf.Abs(world.x) < TidalWorld.Width / 2 && Mathf.Abs(world.y) < TidalWorld.Height / 2)
                    ui.HoverZone = view.World.Area[TidalSampling.Index(world.x, world.y)];
            }
            if (ui.Hovered != next || view.Controller.OverDoor != door)
            {
                view.Controller.OverDoor = door;
                ui.Hovered = next;
                view.MotionDirty = true;
            }
        }

        internal static void Act(this TidalMapView view, TidalAction action, int index = 0)
        {
            TidalControls ui = view.Controls;
            Vector2 center = new Vector2(view.Width * .5f, view.Height * .5f);
            // 演练场与行囊共用冻结的地图，换装、逐帧和倍速不重建海面网格。
            view.HudDirty = true;
            if (!view.InStudio() || action == TidalAction.Close) view.MotionDirty = true;
            switch (action)
            {
                case TidalAction.Controller:
                    ui.Hidden = false;
                    ui.Dialog = action;
                    ui.Notice = null;
                    break;
                case TidalAction.Calendar:
                case TidalAction.Season:
                case TidalAction.DayPhase:
                case TidalAction.Sky:
                case TidalAction.ClockRate:
                case TidalAction.NextDay:
                case TidalAction.SeekWildlife:
                case TidalAction.WeatherEffects:
                    view.ClimateAction(action, index);
                    break;
                case TidalAction.SurvivalSwitch:
                    view.Player.Survival = view.Controller.Survival = !view.Controller.Survival;
                    break;
                case TidalAction.StickSwitch:
                    view.Controller.ShowStick = !view.Controller.ShowStick;
                    break;
                case TidalAction.Stick: break;
                case TidalAction.ToggleDoor: view.DoorAction(index); break;
                case TidalAction.Torch:
                    if (!ui.Paused && !view.Controller.Building && ui.Dialog == TidalAction.None)
                    {
                        view.Notify(view.Player.ToggleTorch());
                        view.ActorDirty = true;
                    }
                    break;
                case TidalAction.Campfire:
                case TidalAction.FeedFire:
                    view.FireAction(index, action == TidalAction.FeedFire);
                    break;
                case TidalAction.Construction:
                case TidalAction.Tool:
                case TidalAction.Rotate:
                case TidalAction.Plot:
                case TidalAction.Place:
                    view.BuildAction(action, index);
                    break;
                case TidalAction.Home: view.Land(); break;
                case TidalAction.Overview: view.ToggleOverview(); break;
                case TidalAction.ZoomIn: view.ZoomAt(center, 1.25f); break;
                case TidalAction.ZoomOut: view.ZoomAt(center, .8f); break;
                case TidalAction.Pause: ui.Paused = !ui.Paused; break;
                case TidalAction.Ecology:
                    ui.Ecology = !ui.Ecology;
                    ui.ExpandLegend = ui.Ecology;
                    view.ClearFilter();
                    break;
                case TidalAction.ExpandLegend:
                    ui.ExpandLegend = true;
                    break;
                case TidalAction.Zone: view.SelectZone(index); break;
                case TidalAction.Species: view.SelectSpecies(index); break;
                case TidalAction.Mini:
                    ui.Chosen = -1;
                    Vector2 local = ui.Pointer / view.UiScale - ui.MapRect.center;
                    view.Go(local.x / ui.MapRect.width * TidalWorld.Width, local.y / ui.MapRect.height * TidalWorld.Height,
                        Mathf.Max(.65f, view.Zoom));
                    break;
                case TidalAction.Close:
                    view.Studio.DragTimeline = false;
                    if (view.Controller.Building) view.EndBuilding();
                    else if (ui.Dialog != TidalAction.None) ui.Dialog = TidalAction.None;
                    else if (ui.Chosen >= 0) ui.Chosen = -1;
                    else if (ui.Ecology && ui.ExpandLegend && view.Zoom <= .25f) ui.ExpandLegend = false;
                    else if (ui.Ecology)
                    {
                        ui.Ecology = false;
                        view.ClearFilter();
                    }
                    break;
                case TidalAction.Seed:
                    ui.Dialog = action;
                    ui.SeedText = view.World.Seed.ToString();
                    ui.ReplaceSeed = true;
                    break;
                case TidalAction.Roll:
                    ui.SeedText = UnityEngine.Random.Range(100000, 1000000).ToString();
                    ui.ReplaceSeed = true;
                    break;
                case TidalAction.Build:
                    if (int.TryParse(ui.SeedText, out int seed) && seed >= 0 && seed <= 999999999)
                    {
                        ui.Dialog = TidalAction.None;
                        view.PendingSeed = seed;
                    }
                    else view.Notify("请先输入 1 至 9 位数字");
                    break;
                case TidalAction.Guide: ui.Dialog = action; break;
                case TidalAction.None:
                case TidalAction.Block:
                    break;
                default:
                    view.StudioAction(action, index);
                    break;
                case TidalAction.Save:
                    if (!ui.Saving) view.ExportAsync().Forget();
                    break;
                case TidalAction.Full:
        #if UNITY_EDITOR
                    var window = UnityEditor.EditorWindow.focusedWindow;
                    if (window != null && window.GetType().Name == "GameView")
                    {
                        window.maximized = !window.maximized;
                        ui.Maximized = window.maximized ? window : null;
                    }
                    else view.Notify("请在游戏视图内按 F");
        #else
                    Screen.fullScreen = !Screen.fullScreen;
        #endif
                    break;
            }
        }

        private static async UniTask ExportAsync(this TidalMapView view)
        {
            TidalWorld world = view.World;
            var token = view.Token;
            view.Controls.Saving = true;
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "TidalIsles");
                string file = Path.Combine(dir, $"TidalIsles-{world.Seed}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
                await UniTask.RunOnThreadPool(() =>
                {
                    using var writer = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
                    world.Write(writer, token);
                    token.ThrowIfCancellationRequested();
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(file, writer.ToString(), new System.Text.UTF8Encoding(false));
                }, cancellationToken: token);
                if (token.IsCancellationRequested) return;
                view.Controls.Dialog = TidalAction.None;
                view.Notify("航图已导出，保存路径见 Unity 控制台");
                UnityGameFramework.Runtime.Log.Info($"[TidalIsles] JSON {file}");
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception e)
            {
                view.Notify("导出失败，详情见 Unity 控制台");
                UnityGameFramework.Runtime.Log.Error($"[TidalIsles] {e}");
            }
            finally
            {
                view.Controls.Saving = false;
                view.HudDirty = view.MotionDirty = true;
            }
        }
    }
}
