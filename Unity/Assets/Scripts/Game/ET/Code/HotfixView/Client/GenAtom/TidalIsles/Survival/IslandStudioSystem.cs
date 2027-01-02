using UnityEngine;
using UnityEngine.InputSystem;

namespace ET.Client
{
    public static class IslandStudioSystem
    {
        internal static float Rate(this IslandStudio s) => s.SpeedIndex switch
        {
            0 => .5f, 1 => 1, 2 => 1.5f, _ => 2
        };

        internal static float Length(this IslandStudio s) =>
            s.Animal < 0 ? IslandPuppet.Duration(s.Pose) : s.WildlifePose switch
            {
                IslandWildlifePose.Idle => 2.4f, IslandWildlifePose.Rest => 3, _ => 1.3f
            };

        internal static void OpenStudio(this TidalMapView view, bool test)
        {
            IslandStudio s = view.Studio;
            IslandSurvivor p = view.Player;
            if (!view.InStudio()) view.MotionDirty = true;
            view.Controls.Dialog = test ? TidalAction.Studio : TidalAction.Pack;
            view.Controls.HoverButton = view.Controls.Hovered = -1;
            view.Controls.Pressed = view.Controls.Dragging = false;
            view.Controls.Notice = null;
            s.ConfirmStart = false;
            s.Hero = p.Hero;
            s.Animal = -1;
            s.Costume.Hand = p.Worn.Hand ?? (test ? "axe" : null);
            s.Costume.Head = p.Worn.Head;
            s.Costume.Body = p.Worn.Body;
            s.Selected = IslandSurvival.Gear(s.Costume.Hand ?? "axe");
            s.Facing = 1;
            s.SpeedIndex = 1;
            s.Play(IslandPose.Idle);
            view.HudDirty = view.ActorDirty = true;
        }

        private static void Play(this IslandStudio s, IslandPose pose, IslandWildlifePose animal = IslandWildlifePose.Idle)
        {
            s.Pose = pose;
            s.WildlifePose = animal;
            s.Clock = 0;
            s.Frozen = s.DragTimeline = false;
            s.Message = null;
        }

        internal static void TickStudio(this TidalMapView view, float dt)
        {
            IslandStudio s = view.Studio;
            if (s.Frozen || s.ConfirmStart) return;
            float length = s.Length();
            s.Clock += dt * s.Rate();
            if (s.Clock >= length)
            {
                s.Clock %= length;
                if (view.Controls.Dialog == TidalAction.Pack) s.Pose = IslandPose.Idle;
            }
            view.PreviewElapsed += dt;
            if (view.PreviewElapsed < 1f / 30) return;
            view.PreviewElapsed %= 1f / 30;
            view.ActorDirty = true;
        }

        internal static void Seek(this TidalMapView view, float x)
        {
            IslandStudio s = view.Studio;
            s.Clock = Mathf.Clamp01((x - s.Timeline.x) / s.Timeline.width) * s.Length();
            s.Frozen = true;
            view.ActorDirty = true;
        }

        internal static void StudioKeys(this TidalMapView view, Keyboard kb)
        {
            if (view.Studio.ConfirmStart || view.Controls.Dialog != TidalAction.Studio) return;
            if (kb.spaceKey.wasPressedThisFrame) view.StudioAction(TidalAction.StopMotion, 0);
            if (kb.leftArrowKey.wasPressedThisFrame) view.StudioAction(TidalAction.Frame, -1);
            if (kb.rightArrowKey.wasPressedThisFrame) view.StudioAction(TidalAction.Frame, 1);
        }

        internal static void StudioAction(this TidalMapView view, TidalAction action, int index)
        {
            IslandStudio s = view.Studio;
            IslandSurvivor p = view.Player;
            bool test = view.Controls.Dialog == TidalAction.Studio;
            var gear = test ? s.Costume : p.Worn;
            view.HudDirty = view.ActorDirty = true;
            s.Message = null;
            if (action != TidalAction.ConfirmStart && action != TidalAction.Embark) s.ConfirmStart = false;
            switch (action)
            {
                case TidalAction.Pack: view.OpenStudio(false); return;
                case TidalAction.Studio: view.OpenStudio(true); return;
                case TidalAction.Locate:
                    view.Go(p.Position.x, p.Position.y, Mathf.Max(.95f, view.Zoom));
                    view.Controls.Chosen = -1;
                    return;
                case TidalAction.Gather: view.RequestGather(); return;
                case TidalAction.Revive: view.ResetSurvivor(p.Hero); return;
                case TidalAction.Hero:
                case TidalAction.Characters:
                    if (!test) return;
                    if (action == TidalAction.Hero) s.Hero = Tables.Instance.DTIslandHero.DataList[index];
                    s.Animal = -1;
                    s.Play(IslandPose.Idle);
                    return;
                case TidalAction.Animal:
                case TidalAction.Wildlife:
                    if (!test) view.OpenStudio(true);
                    s.Animal = index;
                    s.Play(IslandPose.Idle);
                    return;
                case TidalAction.SelectItem:
                    s.Selected = Tables.Instance.DTIslandItem.DataList[index];
                    if (test && s.Animal < 0)
                    {
                        if (s.Selected.Life > 0 && !gear.Wearing(s.Selected.Id)) gear.Toggle(s.Selected);
                        if (s.Selected.Life == 0) s.Play(s.Selected.UsePose());
                        else if (s.Pose is IslandPose.Eat or IslandPose.Treat or IslandPose.Gather) s.Play(IslandPose.Idle);
                    }
                    return;
                case TidalAction.EquipSlot:
                    string id = index == 0 ? gear.Head : index == 1 ? gear.Body : gear.Hand;
                    if (id != null)
                    {
                        if (!test && index == 2) p.StowedHand = null;
                        s.Selected = IslandSurvival.Gear(id);
                        gear.Toggle(s.Selected);
                        if (test && (s.Pose is IslandPose.Treat or IslandPose.Eat)) s.Play(IslandPose.Idle);
                    }
                    return;
                case TidalAction.Undress:
                    gear.Body = gear.Head = gear.Hand = null;
                    return;
                case TidalAction.Make:
                    if (!test) s.Message = p.Craft(s.Selected);
                    return;
                case TidalAction.Use:
                    if (test)
                    {
                        if (s.Selected.Life > 0) gear.Toggle(s.Selected);
                        else s.Play(s.Selected.UsePose());
                    }
                    else
                    {
                        if (s.Selected.Kind == "Building")
                        {
                            view.StartBuilding(s.Selected.Id switch
                            {
                                IslandSite.FireId => IslandTool.Campfire,
                                IslandSite.DoorId => IslandTool.Door,
                                _ => IslandTool.Wall
                            });
                            return;
                        }
                        bool animate = p.Health > 0 && p.Quantity(s.Selected.Id) > 0 && (s.Selected.Kind is "Food" or "Remedy");
                        if (animate) s.Play(s.Selected.UsePose());
                        if (s.Selected.Kind == "Hand") p.StowedHand = null;
                        s.Message = p.Use(s.Selected);
                        if (p.Health <= 0)
                        {
                            view.Controls.Paused = false;
                            view.Controls.Dialog = TidalAction.None;
                        }
                    }
                    return;
                case TidalAction.Pose:
                    if (s.Animal >= 0) s.Play(IslandPose.Idle, (IslandWildlifePose)index);
                    else s.Play((IslandPose)index);
                    return;
                case TidalAction.Speed: s.SpeedIndex = (s.SpeedIndex + 1) % 4; return;
                case TidalAction.Mirror: s.Facing = -s.Facing; return;
                case TidalAction.StopMotion: s.Frozen = !s.Frozen; return;
                case TidalAction.Frame:
                    s.Frozen = true;
                    s.Clock = Mathf.Repeat(s.Clock + index / 30f, s.Length());
                    return;
                case TidalAction.Timeline: view.Seek(view.Controls.Pointer.x / view.UiScale); return;
                case TidalAction.Embark:
                    s.ConfirmStart = !s.ConfirmStart;
                    return;
                case TidalAction.ConfirmStart:
                    if (test && s.ConfirmStart && s.Animal < 0)
                    {
                        view.ResetSurvivor(s.Hero);
                        view.Notify($"{s.Hero.Name}已抵达海滩");
                    }
                    return;
            }
        }
    }
}
