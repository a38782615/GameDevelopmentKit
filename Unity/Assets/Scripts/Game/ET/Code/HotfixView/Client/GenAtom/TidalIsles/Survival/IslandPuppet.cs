using System;
using UnityEngine;

namespace ET.Client
{
    public static class IslandPuppet
    {
        internal static bool InStudio(this TidalMapView view) =>
            view.Controls.Dialog == TidalAction.Studio || view.Controls.Dialog == TidalAction.Pack;

        internal static void Bind(this IslandStudio studio, Texture atlas, string json)
        {
            IslandCastSheet sheet = JsonUtility.FromJson<IslandCastSheet>(json);
            foreach (TidalFrame f in sheet.Frames)
            {
                if (f.X < 0 || f.Y < 0 || f.X + f.W > atlas.width || f.Y + f.H > atlas.height || f.Scale <= 0)
                    throw new FormatException($"海岛图集边界无效 {f.Id}");
                float u = 1f / atlas.width, v = 1f / atlas.height;
                studio.Art.Add(f.Id, new TidalSprite
                {
                    Left = f.Left, Top = f.Top, Width = f.W / f.Scale, Height = f.H / f.Scale,
                    UV = new Vector4(f.X * u, 1 - f.Y * v, (f.X + f.W) * u, 1 - (f.Y + f.H) * v)
                });
            }
            foreach (DRIslandHero hero in Tables.Instance.DTIslandHero.DataList)
            {
                string prefix = hero.Id + ".";
                studio.Rigs.Add(hero.Id, new IslandRig
                {
                    Head = studio.Art[prefix + "head"], Eyes = studio.Art[prefix + "eyes"],
                    Body = studio.Art[prefix + "body"], Arm = studio.Art[prefix + "arm"],
                    Forearm = studio.Art[prefix + "fore"], Palm = studio.Art[prefix + "palm"],
                    Leg = studio.Art[prefix + "leg"], Boot = studio.Art[prefix + "boot"]
                });
            }
            foreach (DRIslandItem item in Tables.Instance.DTIslandItem.DataList)
            {
                if (!studio.Art.ContainsKey(item.Id)) throw new FormatException($"缺少物品图标 {item.Id}");
            }
        }

        private static IslandJoint Child(this IslandJoint parent, float x, float y, float angle = 0)
        {
            float c = Mathf.Cos(parent.Angle), s = Mathf.Sin(parent.Angle);
            return new IslandJoint
            {
                X = parent.X + c * x - s * y,
                Y = parent.Y + s * x + c * y,
                Angle = parent.Angle + angle
            };
        }

        private static void Part(this TidalLayer layer, TidalSprite image, IslandJoint joint, float x, float y,
            float sx, float sy)
        {
            layer.Image(image, x + joint.X * sx, y + joint.Y * sy, sx, sy, joint.Angle * (sx < 0 ? -1 : 1));
        }

        internal static float Duration(IslandPose pose) => pose switch
        {
            IslandPose.Walk => .8f,
            IslandPose.Run => .55f,
            IslandPose.Gather or IslandPose.Swing => IslandSurvival.WorkDuration,
            IslandPose.Eat or IslandPose.Treat => 1,
            IslandPose.Hurt => .65f,
            IslandPose.Rest => 3,
            _ => 2.4f
        };

        internal static void Portrait(this IslandStudio studio, TidalLayer layer, string hero, float x, float y, float size)
        {
            IslandRig rig = studio.Rigs[hero];
            layer.Color = Color.white;
            layer.Image(rig.Head, x, y, size, size);
            layer.Image(rig.Eyes, x, y, size, size);
        }

        internal static void DrawHero(this IslandStudio studio, TidalLayer layer, DRIslandHero hero, IslandOutfit gear,
            IslandPose pose, float phase, float x, float y, float scale, int facing, string prop, bool shadow = true)
        {
            IslandRig rig = studio.Rigs[hero.Id];
            var art = studio.Art;
            float sx = facing * scale;
            float t = phase * (Mathf.PI * 2);
            float wave = Mathf.Sin(t), lift = (1 - Mathf.Cos(t)) * .5f;
            bool walk = pose == IslandPose.Walk || pose == IslandPose.Run;
            bool run = pose == IslandPose.Run;
            float step = walk ? (run ? .91f : .57f) * wave : 0;
            float bow = pose == IslandPose.Gather ? lift : 0;
            float hurt = pose == IslandPose.Hurt ? Mathf.Sin(phase * Mathf.PI) : 0;
            float eat = pose == IslandPose.Eat ? Mathf.Min(1, lift * 1.8f) : 0;
            float treat = pose == IslandPose.Treat ? Mathf.Min(1, lift * 1.6f) : 0;
            float rest = pose == IslandPose.Rest ? 1 : 0;
            float swing = pose == IslandPose.Swing ? Mathf.Sin(t - 1.2f) * lift : 0;
            float lean = (run ? .19f : .025f) + bow * .68f + swing * .33f - hurt * .53f + rest * .19f;
            float rise = walk ? (run ? 5 : 2) * (1 - wave * wave) - (run ? 6 : 3) * wave * wave : 0;
            var hip = new IslandJoint { Y = -47 - rise + 11 * bow + 22 * rest, Angle = lean };
            var torso = hip.Child(0, -lift * 3.3f);
            var head = torso.Child(3, -90, wave * .036f + eat * .18f + rest * .2f - hurt * .1f);
            layer.Color = Color.white;
            if (shadow) layer.Image(art["shade"], x, y + 1, scale, scale);

            // 脚掌着地段抵消小腿旋转，迈步时先屈膝再向前摆动。
            for (int side = -1; side <= 1; side += 2)
            {
                float knee = .08f + (walk ? Mathf.Max(0, Mathf.Cos(t) * side) * (run ? 1.1f : .55f) : 0);
                var thigh = new IslandJoint { X = side * 12, Y = hip.Y, Angle = -side * (.12f + step) - knee * .5f - rest * 1.18f };
                var foot = thigh.Child(0, 23, knee);
                if (!walk && rest == 0) foot.Y = -24;
                else if (rest > 0) foot.Y = -18;
                else
                {
                    float contact = Mathf.Clamp01(.5f - side * Mathf.Cos(t) * 2);
                    foot.Y = Mathf.Lerp(Mathf.Min(-22, foot.Y), -24, contact);
                    foot.Angle *= 1 - .94f * contact;
                }
                layer.Color = side < 0 ? new Color32(199, 196, 202, 255) : Color.white;
                layer.Part(rig.Leg, thigh, x, y, sx, scale);
                layer.Part(rig.Boot, foot, x, y, sx, scale);
            }

            layer.Color = Color.white;
            if (gear.Body == "pack") layer.Part(art[gear.Body], torso, x, y, sx, scale);
            layer.Part(rig.Body, torso, x, y, sx, scale);
            if (gear.Body != null && gear.Body != "pack") layer.Part(art[gear.Body], torso, x, y, sx, scale);
            if (gear.Body == "pack")
            {
                var a = torso.Child(-25, -57);
                var b = torso.Child(14, -9);
                layer.Line(x + a.X * sx, y + a.Y * scale, x + b.X * sx, y + b.Y * scale, 6 * scale, TidalHudGraphics.Tint(0x784229));
                layer.Color = Color.white;
            }
            var back = torso.Child(-25, -50, .21f - step * .82f + hurt * .88f + bow * .46f);
            var fore = back.Child(0, 24, -.1f - wave * .07f - rest * .72f);
            layer.Part(rig.Arm, back, x, y, sx, scale);
            layer.Part(rig.Forearm, fore, x, y, sx, scale);
            layer.Part(rig.Palm, fore.Child(0, 23), x, y, sx, scale);

            // 腕关节既是工具旋转支点，也是手掌的挂点。翻面只改变最终投影。
            bool holding = gear.Hand != null && eat < .25f && treat < .25f && bow < .21f;
            float raise = pose == IslandPose.Swing ? lift : 0;
            float armAngle = holding ? -.78f - raise * .66f + step * .25f : -.26f + step * .9f;
            var upper = torso.Child(26, -50, armAngle - eat * 1.14f - bow * .84f + treat * .17f);
            var lower = upper.Child(0, 24, (holding ? -.89f : -.28f) + raise * .72f - eat * 2.43f - rest * .85f +
                treat * (2.12f + Mathf.Sin(t * 3) * .19f));
            var grip = lower.Child(0, 23);
            layer.Part(rig.Arm, upper, x, y, sx, scale);
            layer.Part(rig.Head, head, x, y, sx, scale);
            bool shut = rest > 0 || (hurt > .4f) || (pose == IslandPose.Idle && phase > .87f && phase < .92f);
            layer.Part(shut ? art["eyeShut"] : rig.Eyes, head, x, y, sx, scale);
            if (gear.Head != null) layer.Part(art[gear.Head], head, x, y, sx, scale);
            layer.Part(rig.Forearm, lower, x, y, sx, scale);
            if (holding)
            {
                var tool = grip;
                float windup = Mathf.Sin(phase * Mathf.PI * 2) * Mathf.Sin(phase * Mathf.PI);
                tool.Angle = (gear.Hand == "pick" ? .39f : .22f) + step * .18f + .05f * wave + bow * .98f;
                if (pose == IslandPose.Swing)
                {
                    tool.Angle = gear.Hand == "spear" ? .22f + 1.22f * lift : tool.Angle + .55f * lift - 1.04f * windup;
                }
                if (gear.Hand == "lamp" || gear.Hand == "torch")
                {
                    if (gear.Hand == "lamp") tool.Angle = wave * .14f;
                    var light = tool.Child(0, gear.Hand == "lamp" ? 39 : -86);
                    float glow = scale * (1 + .08f * Mathf.Sin(t * 4));
                    layer.Part(art["glow"], default, x + sx * light.X, y + scale * light.Y, glow, glow);
                }
                layer.Part(art[gear.Hand], tool, x, y, sx, scale);
            }
            if (prop != null && (eat > .25f || treat > .25f || (pose == IslandPose.Gather && phase >= .45f && phase <= .83f)))
            {
                float size = bow > 0 ? .58f : .46f;
                layer.Image(art[prop], x + sx * grip.X, y + (grip.Y - 10) * scale, sx * size, scale * size);
            }
            layer.Part(rig.Palm, grip, x, y, sx, scale);
        }

        internal static void DrawLighting(this TidalMapView view)
        {
            TidalLayer layer = view.Lighting;
            IslandSurvivor p = view.Player;
            float scale = view.Scale();
            layer.Begin(scale, view.Width * .5f - view.X * scale, view.Height * .5f - view.Y * scale);
            if (!view.Loading && p != null && view.Zoom > .25f && !view.InStudio())
            {
                float x = p.Position.x, y = p.Position.y;
                float clock = p.Age % IslandSurvival.Day;
                if (clock > IslandSurvival.Dusk && !view.Controls.Ecology)
                {
                    // 昼夜渐变只覆盖世界层，航图和交互面板保持原色。
                    float night = Mathf.Min(Mathf.InverseLerp(IslandSurvival.Dusk, IslandSurvival.Night, clock),
                        Mathf.InverseLerp(IslandSurvival.Day, IslandSurvival.Day - 16, clock));
                    layer.Fill(view.X - view.HalfWidth, view.Y - view.HalfHeight, view.HalfWidth * 2, view.HalfHeight * 2,
                        TidalHudGraphics.Tint(0x101e44, (byte)(Mathf.SmoothStep(0, 1, night) * 134)));
                    if (IslandSurvival.Gear(p.Worn.Hand)?.Light > 0)
                    {
                        layer.Color = TidalHudGraphics.Tint(0xffdfac, (byte)(night * 193));
                        float size = 3.5f + .08f * Mathf.Sin(7 * view.Time);
                        layer.Image(view.Studio.Art["glow"], x, y - 32, size, size);
                    }
                    layer.Color = Color.white;
                }
            }
            layer.End();
        }

        internal static void DrawActor(this TidalMapView view)
        {
            TidalLayer layer = view.Actor;
            IslandSurvivor p = view.Player;
            float scale = view.Scale();
            layer.Begin(scale, view.Width * .5f - view.X * scale, view.Height * .5f - view.Y * scale);
            if (!view.Loading && p != null && view.Zoom > .25f && !view.InStudio())
            {
                float x = p.Position.x, y = p.Position.y;
                float phase = p.Pose switch
                {
                    IslandPose.Walk or IslandPose.Run => p.Stride % 1,
                    IslandPose.Gather or IslandPose.Swing => 1 - p.WorkTime / IslandSurvival.WorkDuration,
                    IslandPose.Hurt or IslandPose.Eat or IslandPose.Treat => 1 - p.ActionTime / Duration(p.Pose),
                    _ => p.Age / Duration(p.Pose) % 1
                };
                if (p.Moving) layer.Image(view.Studio.Art["spark"], p.Destination.x, p.Destination.y, 1, 1);
                bool sailing = view.OnWater();
                if (sailing)
                {
                    y += 2 * Mathf.Sin(view.Time * 3);
                    for (int i = -1; i <= 1; i++)
                        layer.Image(view.Studio.Art["wood"], x + i * 21, y + 1, .56f, .48f, -.58f);
                }
                view.Studio.DrawHero(layer, p.Hero, p.Worn, p.Pose, phase, x, y, .49f, p.Facing, p.ActionItem, !sailing);
            }
            layer.End();
            view.ActorDirty = false;
        }
    }
}
