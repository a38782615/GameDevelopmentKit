using System;
using System.Collections.Generic;
using UnityEngine;
using static ET.Client.TidalWorld;

namespace ET.Client
{
    public static class TidalWorldRenderer
    {
        internal static void PrepareWorld(this TidalMapView view)
        {
            // 全黑时不必筛选全图物件或上传地表。首次见光时按最新视口重新生成。
            if (view.Lights.Blackout)
            {
                view.Visible.Clear();
                view.Controller.VisibleBlocks.Clear();
                view.Terrain.Begin();
                view.Terrain.End();
                view.Ground.Begin();
                view.Ground.End();
                view.CameraDirty = false;
                return;
            }
            float scale = view.Scale();
            float left = view.Width * .5f - view.X * scale, top = view.Height * .5f - view.Y * scale;
            view.Background.Begin();
            view.Background.Fill(0, 0, view.Width, view.Height, new Color32(33, 79, 92, 255));
            view.Background.End();
            view.TerrainMaterial.SetFloat("_Ecology", view.Controls.Ecology ? 1 : 0);
            view.TerrainMaterial.SetFloat("_Detail", view.Zoom > .25f ? 1 : 0);
            view.Terrain.Begin(scale, left, top);
            view.Terrain.Tile(new Rect(-Width / 2, -Height / 2, Width, Height), new Vector4(0, 0, 1, 1));
            view.Terrain.End();
            view.Cull();
            view.Ground.Begin(scale, left, top);
            view.CullBuildings();
            if (view.Zoom > .25f)
            {
                view.DrawDetails();
                view.DrawRooms();
                view.Ground.Color = Color.white;
                foreach (int index in view.Visible)
                {
                    TidalItem item = view.World.Items[index];
                    if (item.Kind != TidalKind.Crab) view.Shadow(view.Ground, item, (float)item.X);
                }
            }
            else
            {
                view.DrawDistant();
                view.DrawShelterMarkers();
            }
            view.Ground.End();
            view.CameraDirty = false;
            view.RebuildCount++;
        }

        internal static void Animate(this TidalMapView view)
        {
            float scale = view.Scale();
            float left = view.Width * .5f - view.X * scale, top = view.Height * .5f - view.Y * scale;
            view.Motion.Begin(scale, left, top);
            view.Foreground.Begin(scale, left, top);
            view.Blueprint.Begin(scale, left, top);
            if (view.Zoom > .25f)
            {
                // 无光的黑夜只需刷新操作层。时间、移动、动物和天气模拟仍由各系统推进。
                if (!view.Lights.Blackout)
                {
                    view.DrawSea();
                    view.DrawVisible();
                }
                if (view.Controller.Building) view.DrawPlan();
            }
            view.Motion.End();
            view.Foreground.End();
            view.Blueprint.End();
            view.DrawPortrait();
            view.MotionDirty = false;
            view.DrawCount++;
        }

        private static void Cull(this TidalMapView view)
        {
            TidalWorld world = view.World;
            view.Visible.Clear();
            view.Glints.Clear();
            view.Waves.Clear();
            view.Swells.Clear();
            // 物件按脚底 Y 坐标排好序，视口裁剪后保持遮挡顺序。
            for (int i = 0; i < world.Items.Count; i++)
            {
                TidalItem item = world.Items[i];
                if (item.Y < view.Y - view.HalfHeight - 100) continue;
                if (item.Y > view.Y + view.HalfHeight + 290) break;
                if (Math.Abs(item.X - view.X) < view.HalfWidth + 220 && !view.Player.Absent(i)) view.Visible.Add(i);
            }
            for (int i = 0; i < world.Breakers.Count; i++)
            {
                var point = world.Breakers[i].Points[0];
                if (Math.Abs(point.x - view.X) < view.HalfWidth + 370 && Math.Abs(point.y - view.Y) < view.HalfHeight + 370)
                    view.Waves.Add(i);
            }
            if (view.Zoom <= .25f) return;
            for (int i = 0; i < world.Swells.Count; i++)
            {
                TidalSample s = world.Swells[i];
                if (Math.Abs(s.X - view.X) < view.HalfWidth + 210 && Math.Abs(s.Y - view.Y) < view.HalfHeight + 90)
                    view.Swells.Add(i);
            }
            // 细小反光在远景中已小于一个像素。降低其采样密度，保留所有主波峰和物件。
            int stride = view.Zoom < .4f ? 4 : view.Zoom < .65f ? 2 : 1;
            int first = LowerBound(world.Glints, view.Y - view.HalfHeight - 60);
            for (int i = first - first % stride; i < world.Glints.Count; i += stride)
            {
                TidalSample s = world.Glints[i];
                if (s.Y > view.Y + view.HalfHeight + 60) break;
                if (Math.Abs(s.X - view.X) < view.HalfWidth + 60) view.Glints.Add(i);
            }
        }

        private static int LowerBound(List<TidalSample> samples, float value)
        {
            int first = 0, end = samples.Count;
            while (first < end)
            {
                int mid = (first + end) >> 1;
                if (samples[mid].Y < value) first = mid + 1;
                else end = mid;
            }
            return first;
        }

        private static void DrawDetails(this TidalMapView view)
        {
            var details = view.World.Details;
            TidalSprite[] grains = view.Sprites["grain"];
            // 缩远后稀疏绘制笔触，步长对齐全局索引，平移时装饰不跳动。
            int step = view.Zoom < .38f ? 4 : view.Zoom < .56f ? 2 : 1;
            int start = LowerBound(details, view.Y - view.HalfHeight - 18);
            for (int i = start - start % step; i < details.Count; i += step)
            {
                TidalSample s = details[i];
                if (s.Y > view.Y + view.HalfHeight + 18) break;
                if (Math.Abs(s.X - view.X) < view.HalfWidth + 28)
                    view.Ground.Image(grains[s.Variant], s.X, s.Y, s.Size, s.Size);
            }
        }
    }
}
