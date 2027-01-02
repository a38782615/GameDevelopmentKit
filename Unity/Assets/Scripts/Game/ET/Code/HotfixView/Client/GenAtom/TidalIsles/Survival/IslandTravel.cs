using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    public static class IslandTravel
    {
        private const float WalkSpeed = 132;
        private const float RunSpeed = 215;

        internal static void ResetSurvivor(this TidalMapView view, DRIslandHero hero)
        {
            IslandController controller = view.Controller;
            controller.Building = controller.Drawing = controller.Holding = false;
            controller.Stick = Vector2.zero;
            controller.Move = default;
            controller.Preview = controller.NearDoor = controller.OverDoor = controller.NearFire = -1;
            controller.Inside = 0;
            controller.Rotation = 0;
            view.Player = IslandSurvival.Begin(hero, (float2)view.World.Home, controller.Survival);
            view.Player.EnterWorld(view.World);
            view.Lights.Revision = -1;
            view.Controls.Paused = view.Controls.Hidden = view.Controls.Ecology = false;
            view.Controls.Dialog = TidalAction.None;
            view.Controls.Notice = null;
            view.Studio.ConfirmStart = false;
            view.ClearFilter();
            view.Land();
            view.ActorDirty = true;
        }

        internal static void Travel(this TidalMapView view, Vector2 target, int index = -1)
        {
            IslandSurvivor p = view.Player;
            if (view.Controls.Paused || p.Health <= 0) return;
            if (!p.Navigate(new float2(target.x, target.y), index)) view.Notify("这里走不到，请绕开障碍或打开木门");
            view.Controls.Chosen = -1;
            view.HudDirty = view.MotionDirty = true;
        }

        internal static void RequestGather(this TidalMapView view)
        {
            int index = view.Controls.Chosen;
            if (index < 0) return;
            TidalItem item = view.World.Items[index];
            string error = view.Player.Requirement(index, IslandSurvival.Rule(item.Kind));
            if (view.Controls.Paused) error = "请先解除暂停";
            if (error != null)
            {
                view.Notify(error);
                return;
            }
            view.Travel(new Vector2((float)item.X, (float)item.Y), index);
        }

        internal static void TickSurvivor(this TidalMapView view, float dt)
        {
            IslandSurvivor p = view.Player;
            if (view.Controls.Paused || view.Controls.Dialog != TidalAction.None) return;
            int previous = (int)p.Age;
            IslandPhase priorPhase = p.Period();
            int priorSeason = p.Climate.SeasonIndex;
            string notice = p.Advance(dt * p.Climate.Speed);
            if (priorPhase != p.Period()) view.HudDirty = view.MotionDirty = true;
            if (notice != null) view.Notify(notice);
            if (priorSeason != p.Climate.SeasonIndex) view.Notify($"进入{p.Climate.Season.Name}");
            else if (priorPhase == IslandPhase.Day && p.Period() == IslandPhase.Dusk)
                view.Notify("日落了，按 L 放置篝火，或在行囊中装备灯具");
            if (p.Survival && p.Health <= 0)
            {
                p.Pose = IslandPose.Rest;
                p.Moving = false;
                view.Controls.Hidden = false;
                view.Controls.Dialog = TidalAction.Revive;
                view.Controls.Chosen = -1;
                view.HudDirty = view.ActorDirty = view.MotionDirty = true;
                return;
            }
            if ((int)p.Age != previous)
            {
                if (p.Renew()) view.CameraDirty = view.MotionDirty = true;
                view.HudDirty = true;
            }

            float2 input = view.Controller.Move;
            bool manual = math.lengthsq(input) > .0001f;
            if (manual && (p.Moving || p.Target >= 0 || p.ActionTime > 0)) p.Stop();
            if (p.ActionTime > 0)
            {
                p.ActionTime = math.max(0, p.ActionTime - dt);
                return;
            }
            if (p.WorkTime > 0)
            {
                p.WorkTime -= dt;
                if (p.WorkTime <= 0)
                {
                    int index = p.Target;
                    p.Target = -1;
                    if (p.CanGatherAt(p.Position, index))
                        view.Notify(p.Harvest(index, IslandSurvival.Rule(view.World.Items[index].Kind)));
                    else view.Notify("目标已离开采集范围");
                    view.CameraDirty = view.MotionDirty = view.ActorDirty = true;
                    if (p.ActionTime <= 0) p.Pose = IslandPose.Idle;
                }
                return;
            }
            if (!manual && !p.Moving)
            {
                p.Pose = IslandPose.Idle;
                return;
            }

            IslandRoute route = p.Site.Route;
            if (!manual)
            {
                if (!p.RouteIsClear())
                {
                    view.Replan();
                    return;
                }
                while (route.Cursor < route.Points.Count && math.distancesq(route.Points[route.Cursor], p.Position) < .01f) route.Cursor++;
                if (route.Cursor == route.Points.Count)
                {
                    view.Arrive();
                    return;
                }
            }
            float2 delta = manual ? input : route.Points[route.Cursor] - p.Position;
            float distance = math.length(delta);
            if (math.abs(delta.x) > .01f) p.Facing = delta.x < 0 ? -1 : 1;
            bool run = manual ? view.Controller.Run : math.distancesq(p.Position, p.Destination) > 145 * 145;
            bool sailing = view.OnWater();
            float pace = (run ? RunSpeed : WalkSpeed) * dt * (sailing ? .78f : 1);
            float step = manual ? pace * math.min(1, distance) : math.min(pace, distance);
            float2 expected = math.normalizesafe(delta) * step;
            if (!manual && !p.Clear(p.Position, p.Position + expected))
            {
                view.Replan();
                return;
            }
            float2 position = manual ? p.Slide(p.AlignDoor(view.Controller.NearDoor, expected)) : p.Position + expected;
            float moved = math.distance(position, p.Position);
            p.Position = position;
            p.Stride += moved / (run ? 116 : 96);
            p.Pose = sailing || moved < .001f ? IslandPose.Idle : run ? IslandPose.Run : IslandPose.Walk;
            if (view.Zoom <= .25f) return;
            // 离开视口中心区域再移动相机，避免一步一重建地形。
            if (math.abs(p.Position.x - view.X) > view.HalfWidth * .77f ||
                math.abs(p.Position.y - view.Y) > view.HalfHeight * .69f)
                view.Go(p.Position.x, p.Position.y, view.Zoom);
        }

        private static void Replan(this TidalMapView view)
        {
            IslandSurvivor p = view.Player;
            if (!p.Navigate(p.Destination, p.Target, true)) view.Notify("路线被挡住了，请换个位置");
        }

        private static void Arrive(this TidalMapView view)
        {
            IslandSurvivor p = view.Player;
            p.Moving = false;
            p.Pose = IslandPose.Idle;
            if (p.Target < 0) return;
            int index = p.Target;
            if (!p.CanGatherAt(p.Position, index))
            {
                view.Replan();
                return;
            }
            var rule = IslandSurvival.Rule(view.World.Items[index].Kind);
            string reason = p.Requirement(index, rule);
            if (reason != null)
            {
                p.Target = -1;
                view.Notify(reason);
                return;
            }
            p.Facing = p.Site.Centers[index].x < p.Position.x ? -1 : 1;
            p.Pose = string.IsNullOrEmpty(rule.Tool) ? IslandPose.Gather : IslandPose.Swing;
            p.ActionItem = null;
            if (p.Pose == IslandPose.Gather)
            {
                foreach (string key in rule.Loot.Keys)
                {
                    p.ActionItem = key;
                    break;
                }
            }
            p.WorkTime = IslandSurvival.WorkDuration;
        }

        internal static bool OnWater(this TidalMapView view) =>
            view.World.Level[TidalSampling.Index(view.Player.Position.x, view.Player.Position.y)] < 0;
    }
}
