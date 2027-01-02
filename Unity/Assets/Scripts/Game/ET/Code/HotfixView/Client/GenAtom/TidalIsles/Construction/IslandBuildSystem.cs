using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using static ET.Client.IslandCollision;
using static ET.Client.IslandConstruction;
using static ET.Client.IslandSite;

namespace ET.Client
{
    public static class IslandBuildSystem
    {
        internal static void StartBuilding(this TidalMapView v, IslandTool tool = IslandTool.Cottage)
        {
            var c = v.Controller;
            TidalControls ui = v.Controls;
            ui.Dialog = TidalAction.None;
            ui.Hidden = ui.Ecology = ui.Pressed = ui.Dragging = false;
            ui.HoverButton = ui.Hovered = c.OverDoor = -1;
            ui.Notice = null;
            v.ClearFilter();
            v.ReleaseStick();
            v.Player.Stop();
            c.Building = true;
            c.Drawing = c.FixedPreview = false;
            c.Preview = -1;
            c.Tool = tool;
            c.Rotation = 0;
            if (v.Zoom < .65f) v.Go(v.Player.Position.x, v.Player.Position.y, 1);
            if (tool == IslandTool.Cottage && v.Player.Site.Pieces.Count == 0) v.SuggestSite();
            else if (tool == IslandTool.Campfire) v.SuggestFire();
            else
            {
                int key = Cell(new float2(v.X, v.Y));
                v.ShowPlan(key, key, true);
                v.Go(v.X, v.Y, Mathf.Max(v.Zoom, 1.32f));
            }
        }

        internal static void EndBuilding(this TidalMapView v)
        {
            var c = v.Controller;
            c.Building = c.Drawing = c.FixedPreview = false;
            c.Preview = -1;
            v.Controls.Pressed = v.Controls.Dragging = false;
            v.Controls.HoverButton = -1;
            v.Controls.Notice = null;
            v.HudDirty = v.MotionDirty = true;
        }

        private static void ShowPlan(this TidalMapView v, int start, int end, bool pin)
        {
            var c = v.Controller;
            c.FixedPreview = pin;
            c.Preview = end;
            v.Player.Plan(c.Plan, c.Tool, start, end, c.Rotation);
            v.HudDirty = v.MotionDirty = true;
        }

        internal static void ShiftPlan(this TidalMapView v, int x, int y)
        {
            var c = v.Controller;
            int cell = c.Preview >= 0 ? c.Preview : Cell(new float2(v.X, v.Y));
            int next = Offset(cell, x, y, 0);
            if (next < 0) return;
            v.ShowPlan(next, next, true);
            float2 point = Center(next);
            if (math.abs(point.x - v.X) > v.HalfWidth * .74f || math.abs(point.y - v.Y) > v.HalfHeight * .62f)
                v.Go(point.x, point.y, v.Zoom);
        }

        private static void SuggestSite(this TidalMapView v)
        {
            var c = v.Controller;
            c.Tool = IslandTool.Cottage;
            int around = Cell(new float2(v.X, v.Y));
            int key = v.Player.FindPlot(c.Plan, around, c.Rotation);
            if (key < 0)
            {
                v.Notify("附近没有合适空地，试试移动地图或逐格砌墙");
                v.ShowPlan(around, around, true);
                return;
            }
            c.Preview = key;
            c.FixedPreview = true;
            float2 pos = Center(key);
            v.Go(pos.x, pos.y, Mathf.Max(1.65f, v.Zoom));
        }

        private static void SuggestFire(this TidalMapView v)
        {
            var c = v.Controller;
            int key = v.Player.FindFireSite(c.Plan);
            if (key < 0)
            {
                key = Cell(v.Player.Position);
                v.ShowPlan(key, key, true);
                v.Notify("附近没有干燥空地，请手动选址");
            }
            c.Preview = key;
            c.FixedPreview = true;
            float2 at = Center(key);
            v.Go(at.x, at.y, Mathf.Max(1.4f, v.Zoom));
        }

        internal static void FireAction(this TidalMapView v, int cell, bool feed)
        {
            if (v.Controller.Building || v.Controls.Dialog != TidalAction.None || v.Controls.Paused) return;
            var p = v.Player;
            if (cell < 0) cell = p.NearestFire();
            if (cell >= 0 || feed)
            {
                v.Notify(p.Tend(cell, feed));
            }
            else
            {
                var plan = v.Controller.Plan;
                if (p.FindFireSite(plan) < 0 || !p.Construct(plan))
                {
                    v.Notify(plan.Error ?? "当前无法放置篝火");
                    return;
                }
                p.Stop();
                cell = plan.End;
                v.CameraDirty = true;
                v.Notify(p.Site.Fires[cell].Burning ? "篝火已点燃  •  靠近按 L 开关" : "篝火已放置，按 V 添柴点燃");
            }
            if (cell >= 0 && p.NearestFire() == cell)
            {
                float2 at = Center(cell);
                if (v.Zoom <= .25f || math.abs(at.x - v.X) > v.HalfWidth * .8f || math.abs(at.y - v.Y) > v.HalfHeight * .7f)
                    v.Go(at.x, at.y, Mathf.Max(1, v.Zoom));
            }
            v.Controls.Chosen = -1;
            v.HudDirty = v.MotionDirty = true;
        }

        internal static void ChooseTool(this TidalMapView v, IslandTool tool)
        {
            var c = v.Controller;
            c.Tool = tool;
            c.Drawing = false;
            v.Controls.Notice = null;
            if (tool == IslandTool.Campfire)
            {
                v.SuggestFire();
                return;
            }
            int at = c.Preview < 0 ? Cell(new float2(v.X, v.Y)) : c.Preview;
            v.ShowPlan(at, at, true);
        }

        internal static void BuildAction(this TidalMapView v, TidalAction action, int index)
        {
            IslandController c = v.Controller;
            if (action == TidalAction.Construction)
            {
                if (c.Building) v.EndBuilding();
                else v.StartBuilding();
                return;
            }
            if (!c.Building) return;
            switch (action)
            {
                case TidalAction.Tool:
                    v.ChooseTool((IslandTool)index);
                    break;
                case TidalAction.Rotate:
                    if (c.Tool != IslandTool.Cottage || c.Preview < 0) return;
                    c.Rotation = (c.Rotation + 1) % 4;
                    v.ShowPlan(c.Preview, c.Preview, true);
                    break;
                case TidalAction.Plot:
                    if (c.Tool == IslandTool.Campfire) v.SuggestFire();
                    else v.SuggestSite();
                    break;
                case TidalAction.Place:
                    v.PlacePlan(true);
                    break;
            }
        }

        private static void PlacePlan(this TidalMapView v, bool keepCursor = false)
        {
            var c = v.Controller;
            var p = v.Player;
            if (c.Preview < 0)
            {
                v.Notify("先选择要施工的位置");
                return;
            }
            int rooms = p.Site.Rooms, area = p.Site.Floor.Count;
            if (!p.Construct(c.Plan))
            {
                v.Notify(c.Plan.Error ?? "当前无法施工");
                return;
            }

            string message = null;
            if (p.Site.Rooms > rooms)
                message = $"房屋落成  •  室内共 {p.Site.Floor.Count} 格";
            else if (p.Site.Rooms < rooms)
                message = p.Site.Floor.Count >= area ? $"房间已合并  •  室内共 {p.Site.Floor.Count} 格" :
                    p.Site.Rooms == 0 ? "房间已敞开，室内阴影消失" : $"房间已敞开  •  剩余 {p.Site.Rooms} 间";
            else if (c.Tool == IslandTool.Door)
                message = "已安装木门，结束建造后可点击开合";
            else if (c.Tool == IslandTool.Campfire)
                message = p.Site.Fires[c.Preview].Burning ? "篝火已点燃  •  靠近按 L 开关" : "篝火已放置，按 V 添柴点燃";
            else if (c.Tool == IslandTool.Remove)
                message = $"已回收  砖块 ×{-c.Plan.Bricks}  木门 ×{-c.Plan.Doors}  篝火 ×{-c.Plan.Fires}";
            else if (p.Site.SmallRoom > 0)
                message = $"仅围出 {p.Site.SmallRoom} 格，内部至少需要 {MinimumArea} 格";
            else if (p.Site.WetRooms > 0)
                message = "围墙内有水域，请选择干燥地面";
            int last = c.Preview;
            c.Preview = -1;
            c.Drawing = c.FixedPreview = false;
            v.CameraDirty = v.MotionDirty = v.HudDirty = true;
            v.Controls.Notice = null;
            if (c.Tool == IslandTool.Campfire) v.EndBuilding();
            else if (c.Tool == IslandTool.Cottage)
            {
                v.EndBuilding();
                // 近处落屋后兼顾人物和新房，避免小屏幕下玩家被左下角小地图遮住。
                float2 house = Center(last);
                float2 offset = p.Position - house;
                if (math.abs(offset.x) < v.HalfWidth && math.abs(offset.y) < v.HalfHeight)
                {
                    float2 focus = house + offset * new float2(.36f, .18f);
                    v.Go(focus.x, focus.y, v.Zoom);
                }
            }
            else if (keepCursor) v.ShowPlan(last, last, true);
            if (message != null) v.Notify(message);
        }

        internal static void BuildingKeys(this TidalMapView v, Keyboard keys, float dt)
        {
            if (keys.escapeKey.wasPressedThisFrame || keys.jKey.wasPressedThisFrame)
            {
                v.EndBuilding();
                return;
            }
            if (keys.digit1Key.wasPressedThisFrame) v.ChooseTool(IslandTool.Cottage);
            if (keys.digit2Key.wasPressedThisFrame) v.ChooseTool(IslandTool.Wall);
            if (keys.digit3Key.wasPressedThisFrame) v.ChooseTool(IslandTool.Door);
            if (keys.digit4Key.wasPressedThisFrame) v.ChooseTool(IslandTool.Remove);
            if (keys.digit5Key.wasPressedThisFrame) v.ChooseTool(IslandTool.Campfire);
            if (keys.rKey.wasPressedThisFrame) v.BuildAction(TidalAction.Rotate, 0);
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
            {
                v.BuildAction(TidalAction.Place, 0);
                return;
            }
            if (keys.leftArrowKey.wasPressedThisFrame) v.ShiftPlan(-1, 0);
            if (keys.rightArrowKey.wasPressedThisFrame) v.ShiftPlan(1, 0);
            if (keys.upArrowKey.wasPressedThisFrame) v.ShiftPlan(0, -1);
            if (keys.downArrowKey.wasPressedThisFrame) v.ShiftPlan(0, 1);
            int dx = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
            int dy = (keys.sKey.isPressed ? 1 : 0) - (keys.wKey.isPressed ? 1 : 0);
            if (dx != 0 || dy != 0) v.Go(v.X + dx * 520 * dt / v.Zoom, v.Y + dy * 520 * dt / v.Zoom, v.Zoom);
        }

        internal static void PlanPointer(this TidalMapView v, Vector2 pos, bool down, bool up, bool free, bool touch)
        {
            var c = v.Controller;
            var ui = v.Controls;
            Vector2 world = v.Position(pos);
            int key = Cell(new float2(world.x, world.y));
            if (down && free)
            {
                c.Drawing = true;
                ui.Pressed = false;
                ui.Notice = null;
                v.ShowPlan(key, key, true);
            }
            else if (c.Drawing && key != c.Preview && free)
            {
                int start = c.Tool == IslandTool.Wall || c.Tool == IslandTool.Remove ? c.Plan.Anchor : key;
                v.ShowPlan(start, key, true);
            }
            else if (!c.FixedPreview && !c.Drawing && !touch && free && c.Preview != key)
            {
                v.ShowPlan(key, key, false);
            }
            if (!up || !c.Drawing) return;
            c.Drawing = false;
            if (!free)
            {
                c.FixedPreview = false;
                c.Preview = -1;
                v.MotionDirty = v.HudDirty = true;
                return;
            }
            if (c.Tool != IslandTool.Cottage) v.PlacePlan();
        }
    }
}
