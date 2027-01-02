using Unity.Mathematics;
using UnityEngine;
using static ET.Client.IslandSite;
using static ET.Client.IslandCollision;
using static ET.Client.TidalHudGraphics;

namespace ET.Client
{
    public static class IslandArchitecture
    {
        private const int Shadow = 0x1b1c32;

        internal static TidalLayer DepthLayer(this TidalMapView view, float foot) =>
            foot > view.Player.Position.y ? view.Foreground : view.Motion;

        private static bool Visible(this TidalMapView v, float2 pos) =>
            math.abs(pos.x - v.X) <= v.HalfWidth + 68 && math.abs(pos.y - v.Y) <= v.HalfHeight + 104;

        internal static void CullBuildings(this TidalMapView v)
        {
            var blocks = v.Controller.VisibleBlocks;
            blocks.Clear();
            foreach (int key in v.Player.Site.Pieces)
                if (v.Visible(Center(key))) blocks.Add(key);
            if (v.Player.Site.Fires.Count == 0) return;
            foreach (int key in v.Player.Site.Fires.Keys)
                if (v.Visible(Center(key))) blocks.Add(key);
            blocks.Sort();
        }

        internal static void DrawShelterMarkers(this TidalMapView v)
        {
            var site = v.Player.Site;
            foreach (int key in v.Controller.VisibleBlocks)
            {
                float2 at = Center(key) - Half;
                int color = site.Fires.ContainsKey(key) ? 0xf38732 : site.Blocks[key].Door() ? 0xffdb84 : 0x903729;
                v.Ground.Fill(at.x, at.y, Size, Size, Tint(color));
            }
        }

        internal static void DrawRooms(this TidalMapView v)
        {
            TidalLayer layer = v.Ground;
            IslandSite site = v.Player.Site;
            if (site.Pieces.Count == 0) return;
            TidalSprite[] floor = v.Sprites["house-boards"];
            foreach (int key in site.Floor)
            {
                float2 center = Center(key);
                if (!v.Visible(center)) continue;
                float x = center.x - Half, y = center.y - Half;
                layer.Color = Color.white;
                layer.Image(floor[(key + key / Columns) % 3], center.x, center.y, 1.01f, 1.01f);
                // 整个有效房间使用同一层遮阴。内沿加深，打开的门口透出窄光带。
                layer.Fill(x, y, Size, Size, Tint(Shadow, 95));
                for (int i = 0; i < 4; i++)
                {
                    int other = key + (i == 0 ? -Columns : i == 1 ? 1 : i == 2 ? Columns : -1);
                    if (site.Blocks[other] == IslandBlock.Empty) continue;
                    bool open = site.Blocks[other] == IslandBlock.OpenDoor;
                    for (int j = 0; j < 3; j++)
                    {
                        float width = open ? 34 - 10 * j : 10 - 3 * j;
                        layer.Fill(x + (i == 1 ? Size - width : 0), y + (i == 2 ? Size - width : 0),
                            (i & 1) == 1 ? width : Size, (i & 1) == 1 ? Size : width,
                            open ? Tint(0xffe192, 35) : Tint(Shadow, 38));
                    }
                }
            }
            foreach (int key in v.Controller.VisibleBlocks)
            {
                float2 pos = Center(key) - Half;
                if (site.Blocks[key] is IslandBlock.OpenDoor or IslandBlock.Empty) continue;
                layer.Fill(pos.x + 9, pos.y + 9, Size + 3, Size + 3, Tint(Shadow, 40));
                layer.Fill(pos.x + 5, pos.y + 5, Size + 3, Size + 3, Tint(Shadow, 52));
            }
        }

        private static TidalSprite Tile(this TidalMapView v, int key, IslandBlock block, bool side)
        {
            if (block == IslandBlock.Brick)
                return v.Sprites["house-wall"][(key * 7 + key / Columns * 5) % 3];
            return v.Sprites["house-door"][(side ? 2 : 0) + (block == IslandBlock.OpenDoor ? 1 : 0)];
        }

        internal static void DrawBlock(this TidalMapView v, int key)
        {
            var site = v.Player.Site;
            var block = site.Blocks[key];
            float2 at = Center(key);
            var layer = v.DepthLayer(at.y);
            if (site.Fires.TryGetValue(key, out var fire))
            {
                v.DrawFire(layer, at, key, fire.Radius() / IslandCampfire.Range);
                return;
            }
            bool side = block.Door() && site.SideDoor(key);
            layer.Color = Color.white;
            if (key == v.Controller.OverDoor || key == v.Controller.NearDoor && !v.Controller.Building)
            {
                layer.Color = Tint(0xffefae);
                layer.Image(v.Sprites["halo"][0], at.x, at.y + 12, .6f, .51f);
                layer.Color = Color.white;
            }
            // 盖房时降低实墙高度，便于落子和拆除。游玩时保持完整的立面。
            if (v.Controller.Building)
            {
                layer.Image(v.Tile(key, block, side), at.x, at.y + 10, 1, .47f);
                return;
            }
            layer.Image(v.Tile(key, block, side), at.x, at.y);
            if (block == IslandBlock.Brick) v.SnowOnBlock(layer, at);
        }

        private static void DrawFire(this TidalMapView v, TidalLayer layer, float2 at, int key, float strength)
        {
            layer.Color = Color.white;
            layer.Image(v.Sprites["climate-fire-pit"][0], at.x, at.y);
            if (strength <= 0) return;
            float t = v.Time + key % 97 * .37f;
            TidalSprite[] flames = v.Sprites["climate-fire-flame"];
            float wind = v.Player.Climate.Wind * (.084f + .053f * math.sin(t * 4.2f));
            float height = strength * (1 + .046f * math.sin(t * 12.6f));
            layer.Image(flames[(int)(t * 14) % flames.Length], at.x, at.y - height * 25,
                .44f + strength * .56f, height, 0, -wind);
            var spark = v.Sprites["climate-fire-spark"][0];
            for (int i = 0; i < 5; i++)
            {
                float life = math.frac(t * (.78f + i * .07f) + i * .618f);
                float drift = math.sin(t * 4.6f + i * 5) * 4 + wind * life * 92;
                float size = (.35f + .15f * math.sin(t + i)) * strength;
                layer.Color = Tint(0xffffff, (byte)(255 * (1 - life * life)));
                layer.Image(spark, at.x + drift + (i - 2) * 6, at.y - strength * (16 + life * 56), size, size, wind);
            }
            layer.Color = Color.white;
        }

        internal static int HitStructure(this TidalMapView v, Vector2 world, int item)
        {
            var site = v.Player.Site;
            if ((site.Pieces.Count == 0 && site.Fires.Count == 0) || v.Zoom <= .25f) return -1;
            float2 point = new float2(world.x, world.y);
            int hit = Cell(point);
            if (hit < 0) return -1;
            // 侧门下方的墙面会投影到门格。点击门格本身时，优先响应这扇门。
            if (site.Blocks[hit].Door()) return hit;
            // 从最靠前的立面开始命中，避免隔墙点到被挡住的物件。
            for (int dy = 2; dy >= 0; dy--)
            {
                int key = hit + Columns * dy;
                if (key >= Count) continue;
                bool fire = site.Fires.TryGetValue(key, out var pit);
                if (!fire && site.Blocks[key] == IslandBlock.Empty) continue;
                float2 at = Center(key);
                float height = fire ? (pit.Burning ? 48 : 13) : site.Blocks[key] == IslandBlock.Brick ? 62 : 57;
                if (point.y < at.y - height || point.y > at.y + Half) continue;
                if (item >= 0 && v.World.Items[item].Y >= at.y) return -1;
                if (site.Blocks[key] == IslandBlock.OpenDoor && dy > 0 && point.y > at.y - 40 && math.abs(point.x - at.x) < 12)
                    continue;
                return key;
            }
            return -1;
        }

        internal static void DrawPlan(this TidalMapView v)
        {
            var c = v.Controller;
            TidalLayer layer = v.Blueprint;
            var plan = c.Plan;
            float left = math.max(-TidalWorld.Width / 2, math.floor((v.X - v.HalfWidth) / Size) * Size);
            float top = math.max(-TidalWorld.Height / 2, math.floor((v.Y - v.HalfHeight) / Size) * Size);
            float right = math.min(TidalWorld.Width / 2, v.X + v.HalfWidth + Size);
            float bottom = math.min(TidalWorld.Height / 2, v.Y + v.HalfHeight + Size);
            float unit = 1.1f / v.Scale();
            var grid = Tint(0xfff3d0, 94);
            for (float x = left; x <= right; x += Size) layer.Fill(x, top, unit, bottom - top, grid);
            for (float y = top; y <= bottom; y += Size) layer.Fill(left, y, right - left, unit, grid);
            if (c.Preview < 0) return;
            for (int i = 0; i < plan.Cells.Count; i++)
            {
                int key = plan.Cells[i];
                float2 at = Center(key);
                IslandBlock next = plan.Blocks[i];
                bool remove = c.Tool == IslandTool.Remove;
                bool bad = plan.Invalid.Contains(key);
                bool door = next.Door();
                int color = bad ? 0xff5542 : remove ? 0xff9b55 : door ? 0xffce58 : 0x68f2c9;
                var outline = new Rect(at.x - Half, at.y - Half, Size, Size);
                layer.Fill(outline.x, outline.y, Size, Size, Tint(color, (byte)(next == IslandBlock.Empty && !remove ? 60 : 119)));
                if (!bad && c.Tool == IslandTool.Campfire)
                {
                    layer.Color = Tint(0xffffff, 220);
                    layer.Image(v.Sprites["climate-fire-pit"][0], at.x, at.y + 6, .8f, .8f);
                    layer.Image(v.Sprites["climate-fire-flame"][0], at.x, at.y - 9, .56f, .56f);
                }
                else if (!bad && next != IslandBlock.Empty)
                {
                    bool side = c.Tool == IslandTool.Cottage ? (c.Rotation & 1) != 0 : v.Player.Site.SideDoor(key);
                    layer.Color = Tint(0xffffff, 214);
                    layer.Image(v.Tile(key, next, side), at.x, at.y + 10, .91f, .45f);
                }
                layer.Border(outline, unit * 1.8f, Tint(color, 232));
                if (bad || remove)
                {
                    layer.Line(at.x - 8, at.y - 8, at.x + 8, at.y + 8, unit * 3, Tint(0xffeed2));
                    layer.Line(at.x - 8, at.y + 8, at.x + 8, at.y - 8, unit * 3, Tint(0xffeed2));
                }
            }
        }
    }
}
