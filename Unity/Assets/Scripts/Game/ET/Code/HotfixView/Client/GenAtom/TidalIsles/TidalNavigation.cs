using UnityEngine;
using static ET.Client.TidalWorld;

namespace ET.Client
{
    public static class TidalNavigation
    {
        internal static float Minimum(this TidalMapView view) =>
            Mathf.Min(view.Width * .93f / Width, (view.Height - 156 * view.UiScale) / Height) / view.ArtScale;

        internal static float Scale(this TidalMapView view) => view.Zoom * view.ArtScale;

        internal static bool Overview(this TidalMapView view) => view.Zoom <= view.Minimum() + .002f;

        internal static void Resize(this TidalMapView view)
        {
            bool overview = view.Width > 0 && view.Overview();
            view.Width = Mathf.Max(Screen.width, 1);
            view.Height = Mathf.Max(Screen.height, 1);
            view.UiScale = Mathf.Clamp(Mathf.Min(view.Width / 1310f, view.Height / 790f), .15f, 1.7f);
            float density = Mathf.Max(1, Mathf.Min(view.Width / 1920f, view.Height / 1080f));
            view.ArtScale = Mathf.Clamp(Mathf.Min(view.Width / 750f, view.Height / 740f), .25f, density);
            view.Go(view.X, view.Y, overview ? view.Minimum() : view.Zoom);
        }

        internal static void Go(this TidalMapView view, float x, float y, float zoom)
        {
            float oldZoom = view.Zoom;
            view.Zoom = Mathf.Clamp(zoom, view.Minimum(), 2.25f);
            if (oldZoom > .25f && view.Zoom <= .25f) view.Controls.ExpandLegend = false;
            view.HalfWidth = view.Width / (2 * view.Scale());
            view.HalfHeight = view.Height / (2 * view.Scale());
            float dx = Mathf.Max(0, Width / 2 - view.HalfWidth);
            float dy = Mathf.Max(0, Height / 2 - view.HalfHeight);
            view.X = Mathf.Clamp(x, -dx, dx);
            view.Y = Mathf.Clamp(y, -dy, dy);
            view.Controls.Hovered = -1;
            view.Controls.HoverZone = -1;
            view.CameraDirty = view.HudDirty = view.MotionDirty = true;
        }

        internal static void ZoomAt(this TidalMapView view, Vector2 pointer, float factor)
        {
            float zoom = Mathf.Clamp(view.Zoom * factor, view.Minimum(), 2.25f);
            float delta = (1 / view.Zoom - 1 / zoom) / view.ArtScale;
            view.Go(view.X + (pointer.x - view.Width * .5f) * delta, view.Y + (pointer.y - view.Height * .5f) * delta, zoom);
        }

        internal static Vector2 Position(this TidalMapView view, Vector2 screen) =>
            new Vector2(view.X + (screen.x - view.Width * .5f) / view.Scale(),
                view.Y + (screen.y - view.Height * .5f) / view.Scale());

        internal static void Land(this TidalMapView view)
        {
            view.Controls.BeforeOverview = default;
            view.Controls.Chosen = -1;
            // 竖屏留出船首空间，地图导出和生态网格的起点保持原坐标。
            float offset = Mathf.Clamp(465 - view.Width / (2 * view.ArtScale), 0, 115);
            view.Go((float)view.World.Home.x - offset, (float)view.World.Home.y, 1);
        }

        internal static void ToggleOverview(this TidalMapView view)
        {
            TidalControls ui = view.Controls;
            ui.Chosen = -1;
            if (!view.Overview())
            {
                ui.BeforeOverview = new Vector3(view.X, view.Y, view.Zoom);
                view.Go(0, 0, view.Minimum());
                return;
            }
            Vector3 old = ui.BeforeOverview;
            if (old.z > 0) view.Go(old.x, old.y, old.z);
            else view.Land();
            ui.BeforeOverview = default;
        }

        internal static void Focus(this TidalMapView view, int index, float zoom)
        {
            TidalItem item = view.World.Items[index];
            float h = view.Config.Species[(int)item.Kind].Height * (float)item.Size * .42f;
            float shift = 160 * view.UiScale / (zoom * view.ArtScale);
            view.Go((float)item.X + shift, (float)item.Y - h, zoom);
        }

        internal static void ClearFilter(this TidalMapView view)
        {
            TidalControls ui = view.Controls;
            ui.Zone = ui.Filter = ui.Chosen = -1;
            ui.Occurrence = 0;
            ui.Matches.Clear();
            view.CameraDirty = view.HudDirty = view.MotionDirty = true;
        }

        internal static void SelectZone(this TidalMapView view, int zone)
        {
            TidalControls ui = view.Controls;
            var list = view.World.Zones[zone];
            if (list.Count == 0) return;
            int index = list[0];
            foreach (int n in list)
            {
                if (view.World.Items[n].Radius > view.World.Items[index].Radius) index = n;
            }
            if (ui.Zone == zone) index = list[UnityEngine.Random.Range(0, list.Count)];
            view.ClearFilter();
            ui.Zone = zone;
            view.Focus(index, .81f);
        }

        internal static void SelectSpecies(this TidalMapView view, int species)
        {
            TidalControls ui = view.Controls;
            if (ui.Filter != species)
            {
                ui.Matches.Clear();
                foreach (int index in view.World.Zones[ui.Zone])
                {
                    if ((int)view.World.Items[index].Kind == species) ui.Matches.Add(index);
                }
                ui.Filter = species;
                ui.Occurrence = 0;
            }
            else if (ui.Matches.Count > 0)
            {
                ui.Occurrence = (ui.Occurrence + 1) % ui.Matches.Count;
            }
            if (ui.Matches.Count != 0) view.Focus(ui.Matches[ui.Occurrence], 1);
        }

        internal static float ItemX(this TidalMapView view, TidalItem item)
        {
            if (item.Kind != TidalKind.Crab) return (float)item.X;
            float t = view.Time;
            float x = (float)item.X + 22 * Mathf.Sin((float)item.Phase + t * .84f + Mathf.Sin(t * 1.68f) * .48f);
            return view.World.Level[TidalSampling.Index(x, item.Y)] > 6 ? x : (float)item.X;
        }

        internal static int Hit(this TidalMapView view, Vector2 world)
        {
            if (view.Zoom <= .25f) return -1;
            for (int i = view.Visible.Count - 1; i >= 0; i--)
            {
                int index = view.Visible[i];
                if (view.Player.Harvested.ContainsKey(index)) continue;
                TidalItem item = view.World.Items[index];
                TidalSpecies species = view.Config.Species[(int)item.Kind];
                float size = (float)item.Size;
                float dx = world.x - view.ItemX(item), dy = (float)item.Y - world.y;
                if (dy < -10 || dy > species.Height * size) continue;
                float r = species.Width * size;
                if (item.Kind == TidalKind.Palm)
                {
                    if (dy > 90 * size ? Mathf.Abs(dx + 42 * item.Flip * size) < r :
                        Mathf.Abs(dx + item.Flip * dy * dy * .0026f / size) < 20 * size) return index;
                }
                else if (Mathf.Abs(dx) < r) return index;
            }
            return -1;
        }
    }
}
