using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ET.Client
{
    public static class IslandTravel
    {
        private const float Reach = 42;
        private const float WalkSpeed = 132;
        private const float RunSpeed = 215;

        internal static void ResetSurvivor(this TidalMapView view, DRIslandHero hero)
        {
            view.Player = IslandSurvival.Begin(hero, (float2)view.World.Home);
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
            p.WorkTime = 0;
            p.ActionTime = 0;
            p.Target = index;
            float2 limit = new float2(TidalWorld.Width * .5f - 8, TidalWorld.Height * .5f - 8);
            p.Destination = math.clamp(new float2(target.x, target.y), -limit, limit);
            p.Moving = true;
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
            string notice = p.Advance(dt);
            if (notice != null) view.Notify(notice);
            if (p.Health <= 0)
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
                if ((int)p.Age % (int)IslandSurvival.Day == (int)IslandSurvival.Dusk)
                    view.Notify("日落了，记得在入夜前点灯");
            }

            Keyboard kb = Keyboard.current;
            float2 input = default;
            if (kb != null && !kb.ctrlKey.isPressed && !kb.altKey.isPressed)
            {
                input.x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                input.y = (kb.sKey.isPressed ? 1 : 0) - (kb.wKey.isPressed ? 1 : 0);
            }
            bool manual = math.lengthsq(input) > 0;
            if (manual)
            {
                p.Moving = false;
                p.Target = -1;
                p.WorkTime = p.ActionTime = 0;
            }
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
                    view.Notify(p.Harvest(index, IslandSurvival.Rule(view.World.Items[index].Kind)));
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

            float2 delta = manual ? input : p.Destination - p.Position;
            float distance = math.length(delta);
            if (math.abs(delta.x) > .01f) p.Facing = delta.x < 0 ? -1 : 1;
            float stop = p.Target >= 0 ? Reach : 0;
            if (!manual && distance <= stop + .25f)
            {
                p.Moving = false;
                p.Pose = IslandPose.Idle;
                if (p.Target >= 0)
                {
                    var rule = IslandSurvival.Rule(view.World.Items[p.Target].Kind);
                    string reason = p.Requirement(p.Target, rule);
                    if (reason != null)
                    {
                        p.Target = -1;
                        view.Notify(reason);
                        return;
                    }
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
                return;
            }
            bool run = manual ? kb.shiftKey.isPressed : distance > 145;
            bool sailing = view.OnWater();
            float step = (run ? RunSpeed : WalkSpeed) * dt * (sailing ? .78f : 1);
            if (!manual) step = math.min(step, distance - stop);
            float2 bound = new float2(TidalWorld.Width * .5f - 8, TidalWorld.Height * .5f - 8);
            p.Position = math.clamp(p.Position + math.normalizesafe(delta) * step, -bound, bound);
            p.Stride += step / (run ? 116 : 96);
            p.Pose = sailing ? IslandPose.Idle : run ? IslandPose.Run : IslandPose.Walk;
            if (view.Zoom <= .25f) return;
            // 离开视口中心区域再移动相机，避免一步一重建地形。
            if (math.abs(p.Position.x - view.X) > view.HalfWidth * .77f ||
                math.abs(p.Position.y - view.Y) > view.HalfHeight * .69f)
                view.Go(p.Position.x, p.Position.y, view.Zoom);
        }

        internal static bool OnWater(this TidalMapView view) =>
            view.World.Level[TidalSampling.Index(view.Player.Position.x, view.Player.Position.y)] < 0;
    }
}
