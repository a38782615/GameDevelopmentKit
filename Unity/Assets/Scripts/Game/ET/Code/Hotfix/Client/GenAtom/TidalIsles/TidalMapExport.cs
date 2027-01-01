using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using static ET.Client.TidalWorld;

namespace ET.Client
{
    public static class TidalMapExport
    {
        // 与 HTML 的 TidalIsles-1 格式相同。以行程编码逐行写入，避免把整张地图转成 JSON 字符串。
        public static void Write(this TidalWorld world, TextWriter output, CancellationToken token)
        {
            using var json = new JsonTextWriter(output) { CloseOutput = false };
            var serializer = JsonSerializer.CreateDefault();
            json.WriteStartObject();
            json.WritePropertyName("format");
            json.WriteValue("TidalIsles-1");
            json.WritePropertyName("seed");
            json.WriteValue(world.Seed);
            json.WritePropertyName("home");
            serializer.Serialize(json, new { world.Home.x, world.Home.y });
            json.WritePropertyName("grid");
            json.WriteStartObject();
            json.WritePropertyName("origin");
            serializer.Serialize(json, new[] { -Width / 2, -Height / 2 });
            json.WritePropertyName("spacing");
            json.WriteValue(Spacing);
            json.WritePropertyName("columns");
            json.WriteValue(Columns);
            json.WritePropertyName("rows");
            json.WriteValue(Rows);
            json.WritePropertyName("encoding");
            json.WriteValue("rows of [biome,runLength,...], +X east, +Y south");
            json.WritePropertyName("data");
            json.WriteStartArray();
            for (int y = 0; y < Rows; y++)
            {
                token.ThrowIfCancellationRequested();
                json.WriteStartArray();
                int i = y * Columns, end = i + Columns;
                while (i < end)
                {
                    int start = i;
                    byte zone = world.Area[i++];
                    while (i < end && world.Area[i] == zone) i++;
                    json.WriteValue(zone);
                    json.WriteValue(i - start);
                }
                json.WriteEndArray();
            }
            json.WriteEndArray();
            json.WriteEndObject();
            json.WritePropertyName("islands");
            serializer.Serialize(json, world.Islands.Select(k => new
            {
                x = k.X, y = k.Y, a = k.A, b = k.B, recipe = k.Recipe, mangrove = k.Mangrove,
                cells = k.Cells.Select(c => new { x = c.X, y = c.Y, type = c.Type })
            }));
            json.WritePropertyName("biomes");
            json.WriteStartArray();
            TidalSpecies[] species = world.Config.Species;
            for (int id = 0; id < world.Zones.Length; id++)
            {
                TidalZone zone = world.Config.Zones[id];
                var byType = new Dictionary<string, int>();
                for (int kind = 0; kind < species.Length; kind++)
                {
                    if (world.Counts[id, kind] > 0) byType.Add(species[kind].Id, world.Counts[id, kind]);
                }
                serializer.Serialize(json, new { id, name = zone.Name, color = zone.Color, count = world.Zones[id].Count, byType });
            }
            json.WriteEndArray();
            json.WritePropertyName("species");
            serializer.Serialize(json, species.Select((s, i) => new { id = s.Id, name = s.Name, count = world.Totals[i] }));
            json.WritePropertyName("objects");
            serializer.Serialize(json, world.Items.Select(o => new
            {
                species = species[(int)o.Kind].Id, x = o.X, y = o.Y, biome = o.Zone, size = o.Size,
                phase = o.Phase, variant = o.Variant, flip = o.Flip
            }));
            json.WriteEndObject();
        }
    }
}
