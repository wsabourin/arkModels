using System.Text.RegularExpressions;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Assets;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ArkExtractor;

/// <summary>
/// ARK colour regions: a dino's DinoColorSet (region names + allowed colour
/// names per region) resolved against the game's master colour table.
///
/// The colour table is PrimalGameData's ColorDefinitions array. The game-data
/// CDO does not deserialize (unversioned schema gap), so the array is read from
/// the raw export bytes: fixed-stride records of FName ColorName + FLinearColor,
/// in colour-ID order (ID = index + 1; matches ark.wiki.gg Color IDs: 1 Red,
/// 2 Blue, ... 100 Cream). Values are linear; sRGB hex is derived for display.
/// </summary>
public static class Colors
{
    public const string GameDataPath = "ShooterGame/Content/PrimalEarth/CoreBlueprints/COREMEDIA_PrimalGameData_BP";

    public sealed record ColorEntry(int Id, string Name, float[] Linear, string SrgbHex);

    public sealed record Region(int Index, string Name, List<ColorEntry> Palette, ColorEntry? Default, string DefaultSource);

    public sealed record ColorData(string? ColorSet, List<Region> Regions, List<int> UnusedRegions, List<ColorEntry> Table, List<string> Warnings);

    public static ColorData Read(DefaultFileProvider provider, string? colorSetPath, string sourceDir, IReadOnlyList<Discovery.MaterialInfo> materials)
    {
        var warnings = new List<string>();
        var table = ReadColorTable(provider);
        var byName = table.GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(sourceDir);
        File.WriteAllText(Path.Combine(sourceDir, "color_table.json"), JsonConvert.SerializeObject(table, Formatting.Indented));

        var regions = new List<Region>();
        if (colorSetPath != null)
        {
            var (raw, defs) = ReadColorSet(provider, colorSetPath);
            if (defs.Count == 0) throw new InvalidDataException($"{colorSetPath}: colour set has no region definitions");
            File.WriteAllText(Path.Combine(sourceDir, $"{Discovery.Stem(colorSetPath)}.json"), raw);
            foreach (var (index, rawName, entries) in defs.OrderBy(d => d.Index))
            {
                var name = rawName.Length > 0 ? rawName : $"region {index}";
                if (rawName.Length > 64)
                {
                    // not a name (Arthro: a pasted colour list); the source JSON keeps it
                    warnings.Add($"region {index}: region name is {rawName.Length} characters of free text, labelled 'region {index}'");
                    name = $"region {index}";
                }
                var palette = new List<ColorEntry>();
                foreach (var e in entries)
                    if (byName.TryGetValue(e, out var c)) palette.Add(c);
                    else warnings.Add($"region {index} ({name}): colour '{e}' not in the colour table");
                // a region with no allowed colours is a placeholder ("N/A" on the Megalodon): unused
                if (palette.Count == 0) continue;
                // default: the game's own undyed region colour (ColorN on the body material,
                // else on another material), else the first allowed colour
                var source = materials.OrderBy(m => m.BlendMode == "opaque" ? 0 : 1)
                    .FirstOrDefault(m => m.Vectors.ContainsKey($"Color{index}"));
                if (source != null)
                {
                    var c = source.Vectors[$"Color{index}"][..3];
                    regions.Add(new Region(index, name, palette, new ColorEntry(0, "Game default", c, SrgbHex(c)), $"material {source.Name} Color{index}"));
                }
                else
                    regions.Add(new Region(index, name, palette, palette.FirstOrDefault(), "firstPaletteEntry"));
            }
        }
        var unused = Enumerable.Range(0, 6).Where(i => regions.All(r => r.Index != i)).ToList();
        return new ColorData(colorSetPath, regions, unused, table, warnings);
    }

    /// <summary>
    /// ColorSetDefinitions[i] = {RegionName, ColorEntryNames[]} from the colour set's class
    /// default object. Read from the raw bytes (<see cref="ReadColorSetRaw"/>): the property
    /// parse fails on some sets (Therizino_new: "Could not read ... correctly", returns an
    /// empty object). When the parse does succeed, it must agree with the raw read.
    /// </summary>
    private static (string Raw, List<(int Index, string Name, List<string> Entries)> Defs) ReadColorSet(DefaultFileProvider provider, string path)
    {
        var package = provider.LoadPackage($"{path}.uasset");
        // a region with no allowed colours cannot be dyed ("none", "" on Sinomacrops and
        // Ceratosaurus); both readings drop it, and names are compared trimmed
        static List<(int Index, string Name, List<string> Entries)> Usable(IEnumerable<(int Index, string Name, List<string> Entries)> d) =>
            d.Where(x => x.Entries.Count > 0).Select(x => (x.Index, x.Name.Trim(), x.Entries)).ToList();
        var defs = Usable(ReadColorSetRaw(provider, path, (AbstractUePackage)package));

        string raw = "{}";
        var parsed = new List<(int Index, string Name, List<string> Entries)>();
        try
        {
            var cdo = package.GetExports().FirstOrDefault(e => e.Name.StartsWith("Default__"));
            if (cdo != null)
            {
                raw = JsonConvert.SerializeObject(cdo, Formatting.Indented);
                var props = JObject.Parse(raw)["Properties"] as JObject ?? new JObject();
                foreach (var prop in props.Properties())
                {
                    var m = Regex.Match(prop.Name, @"^ColorSetDefinitions(?:\[(\d+)\])?$");
                    if (!m.Success) continue;
                    var index = m.Groups[1].Success ? int.Parse(m.Groups[1].Value) : 0;
                    var name = prop.Value["RegionName"]?.ToString() ?? "";
                    var entries = (prop.Value["ColorEntryNames"] as JArray)?.Select(x => x.ToString()).ToList() ?? [];
                    parsed.Add((index, name, entries));
                }
            }
        }
        catch (Exception) { /* the raw read is authoritative */ }
        parsed = Usable(parsed);
        if (parsed.Count > 0)
        {
            string Key(IEnumerable<(int Index, string Name, List<string> Entries)> d) =>
                string.Join("|", d.OrderBy(x => x.Index).Select(x => $"{x.Index}:{x.Name}:{string.Join(",", x.Entries)}"));
            if (Key(parsed) != Key(defs))
                throw new InvalidDataException($"{path}: raw colour set read disagrees with the property parse\n raw:    {Key(defs)}\n parsed: {Key(parsed)}");
        }
        // evidence: what was read, and how
        var evidence = new JObject
        {
            ["Source"] = path,
            ["Reader"] = parsed.Count > 0 ? "raw bytes (agrees with the property parse)" : "raw bytes (property parse failed or was empty)",
            ["ColorSetDefinitions"] = new JArray(defs.Select(d => new JObject
            {
                ["Index"] = d.Index, ["RegionName"] = d.Name, ["ColorEntryNames"] = new JArray(d.Entries),
            })),
            ["PropertyParse"] = JToken.Parse(raw),
        };
        return (evidence.ToString(Formatting.Indented), defs);
    }

    /// <summary>
    /// Raw reader for the colour set CDO. Unversioned property layout (UE5):
    /// a header of uint16 fragments (bits 0-6 skip, bit 7 has-zeros, bit 8 last, bits 9-15
    /// value count) selects which of ColorSetDefinitions[0..5] are present; each element is
    /// a struct with its own header over {RegionName (FString), ColorEntryNames (TArray of
    /// FName)}. Every byte offset is tried as the header start; a candidate is accepted only
    /// when the whole structure parses (indices 0..5, printable strings, every FName in the
    /// name map, at least one region) and exactly one candidate does.
    /// </summary>
    internal static List<(int Index, string Name, List<string> Entries)> ReadColorSetRaw(DefaultFileProvider provider, string path, AbstractUePackage pkg)
    {
        var names = pkg.NameMap.Select(n => n.Name).ToArray();
        var data = provider.Files[$"{path}.uasset"].Read();
        var hits = new List<(int Offset, int End, List<(int, string, List<string>)> Defs)>();
        for (var o = 0; o + 8 < data.Length; o++)
        {
            var end = o;
            if (TryParseColorSet(data, ref end, names) is { Count: > 0 } d) hits.Add((o, end, d));
        }
        if (hits.Count == 0) throw new InvalidDataException($"{path}: colour set definitions not found in the raw bytes");
        // A later fragment of the real header can parse on its own (Doed: 0x0400 0x0502 is
        // [0,1] skip 2 [4,5]; starting at 0x0502 reads the first two records as regions 2,3
        // and stops). The real parse covers every record, so it ends furthest.
        if (Environment.GetEnvironmentVariable("ARK_DEBUG_COLORS") != null)
            foreach (var h in hits)
                Console.Error.WriteLine($"COLORHIT {h.Offset}..{h.End}: {string.Join(" | ", h.Defs.Select(x => $"{x.Item1}:'{x.Item2}':{x.Item3.Count}"))}");
        // The real parse accounts for the most content: most colour entries, then the furthest
        // end. A fragment of the real header parses part of it (Doed: reading the first two
        // records as regions 2,3), and four zero bytes after a stray header parse as a region
        // with no entries that can end a byte past the real one (ShoulderDragon_Autumn).
        var most = hits.Max(h => h.Defs.Sum(x => x.Item3.Count));
        var furthest = hits.Where(h => h.Defs.Sum(x => x.Item3.Count) == most).Max(h => h.End);
        var best = hits.Where(h => h.End == furthest && h.Defs.Sum(x => x.Item3.Count) == most).ToList();
        string Key(List<(int, string, List<string>)> d) => string.Join("|", d.Select(x => $"{x.Item1}:{x.Item2}:{x.Item3.Count}"));
        if (best.Select(h => Key(h.Defs)).Distinct().Count() > 1)
            throw new InvalidDataException($"{path}: {best.Count} different colour set parses end at {furthest} (offsets {string.Join(", ", best.Select(h => h.Offset))})");
        return best[0].Defs;
    }

    private static List<(int, string, List<string>)>? TryParseColorSet(byte[] data, ref int p, string[] names)
    {
        var top = ReadUnversionedHeader(data, ref p);
        if (top == null || top.Count == 0 || top.Any(x => x.Index > 5)) return null;
        var defs = new List<(int, string, List<string>)>();
        foreach (var (index, zero) in top)
        {
            if (zero) continue; // a default (empty) element is not serialized
            var sub = ReadUnversionedHeader(data, ref p);
            if (sub == null || sub.Any(x => x.Index > 2)) return null;
            string? region = null;
            var entries = new List<string>();
            var hasEntries = false;
            foreach (var (si, sz) in sub)
            {
                if (sz) continue;
                if (si == 0)
                {
                    if ((region = ReadFString(data, ref p)) == null) return null;
                }
                else if (si == 2)
                {
                    // third member, an array of floats (RockDrake: 20 values 0.9 .. 0.1; looks
                    // like per-colour random weights, name unrecovered). Read and skipped.
                    if (p + 4 > data.Length) return null;
                    var n = BitConverter.ToInt32(data, p); p += 4;
                    if (n < 0 || n > 256 || p + 4L * n > data.Length) return null;
                    for (var k = 0; k < n; k++, p += 4)
                        if (!float.IsFinite(BitConverter.ToSingle(data, p))) return null;
                }
                else
                {
                    if (p + 4 > data.Length) return null;
                    var n = BitConverter.ToInt32(data, p); p += 4;
                    if (n < 0 || n > 256 || p + 8L * n > data.Length) return null;
                    hasEntries = true;
                    for (var k = 0; k < n; k++, p += 8)
                    {
                        var ni = BitConverter.ToInt32(data, p);
                        if (ni < 0 || ni >= names.Length || BitConverter.ToInt32(data, p + 4) != 0) return null;
                        entries.Add(names[ni]);
                    }
                }
            }
            // RegionName is optional: Bigfoot's regions carry only colours (header 0x0301 skips it).
            // A region needs evidence: a non-empty name or a serialized entry array (even an
            // empty one: Ceratosaurus region 2). An empty name alone is four zero bytes, which
            // follow any stray header (a false parse that ended further won on ShoulderDragon_Autumn).
            if (string.IsNullOrEmpty(region) && !hasEntries) return null;
            defs.Add((index, region ?? "", entries));
        }
        return defs;
    }

    /// <summary>UE5 FUnversionedHeader: (property index, is zero) for each serialized property; null when malformed.</summary>
    private static List<(int Index, bool Zero)>? ReadUnversionedHeader(byte[] data, ref int p)
    {
        var props = new List<int>();
        var anyZeros = false;
        var index = 0;
        for (var guard = 0; ; guard++)
        {
            if (guard > 16 || p + 2 > data.Length) return null;
            var f = BitConverter.ToUInt16(data, p); p += 2;
            int skip = f & 0x7F, count = f >> 9;
            anyZeros |= (f & 0x80) != 0;
            index += skip;
            for (var k = 0; k < count; k++) props.Add(index++);
            if ((f & 0x100) != 0) break;
        }
        if (props.Count == 0) return null;
        var zeros = new bool[props.Count];
        if (anyZeros)
        {
            var bytes = props.Count <= 8 ? 1 : props.Count <= 16 ? 2 : 4 * ((props.Count + 31) / 32);
            if (p + bytes > data.Length) return null;
            for (var k = 0; k < props.Count; k++) zeros[k] = (data[p + k / 8] & (1 << (k % 8))) != 0;
            p += bytes;
        }
        return props.Select((x, k) => (x, zeros[k])).ToList();
    }

    private static string? ReadFString(byte[] data, ref int p)
    {
        if (p + 4 > data.Length) return null;
        var len = BitConverter.ToInt32(data, p);
        if (len == 0) { p += 4; return ""; } // an empty FString is serialized as length 0
        // names are free text: a designer pasted a colour list into two Arthro region names
        // (540 characters); GasBags ends one with a newline
        if (len < 1 || len > 4096 || p + 4 + len > data.Length || data[p + 4 + len - 1] != 0) return null;
        for (var k = 0; k < len - 1; k++)
        {
            var b = data[p + 4 + k];
            if ((b < 32 || b > 126) && b != (byte)'\n' && b != (byte)'\r' && b != (byte)'\t') return null;
        }
        var s = System.Text.Encoding.ASCII.GetString(data, p + 4, len - 1);
        p += 4 + len;
        return s;
    }

    /// <summary>
    /// Locates the ColorDefinitions array by its first two known records (Red = 1,0,0 then
    /// Blue = 0,0,1), which also fixes the record stride, then reads records until one
    /// stops being a valid FName + colour.
    /// </summary>
    public static List<ColorEntry> ReadColorTable(DefaultFileProvider provider)
    {
        var pkg = (AbstractUePackage)provider.LoadPackage($"{GameDataPath}.uasset");
        var names = pkg.NameMap.Select(n => n.Name).ToArray();
        var data = provider.Files[$"{GameDataPath}.uasset"].Read();
        var red = Array.IndexOf(names, "Red");
        var blue = Array.IndexOf(names, "Blue");
        if (red < 0 || blue < 0) throw new InvalidDataException("colour table: names Red/Blue not in the game-data name map");

        int I(int o) => BitConverter.ToInt32(data, o);
        float F(int o) => BitConverter.ToSingle(data, o);
        bool IsName(int o, int idx) => I(o) == idx && I(o + 4) == 0;

        for (var o = 0; o + 64 < data.Length; o++)
        {
            if (!IsName(o, red) || F(o + 8) != 1f || F(o + 12) != 0f || F(o + 16) != 0f) continue;
            for (var stride = 24; stride <= 64; stride++)
            {
                var b = o + stride;
                if (!IsName(b, blue) || F(b + 8) != 0f || F(b + 12) != 0f || F(b + 16) != 1f) continue;
                var table = new List<ColorEntry>();
                for (var p = o; p + 24 <= data.Length; p += stride)
                {
                    var ni = I(p);
                    if (ni < 0 || ni >= names.Length || I(p + 4) != 0) break;
                    var c = new[] { F(p + 8), F(p + 12), F(p + 16) };
                    if (c.Any(x => !float.IsFinite(x) || x < 0 || x > 50)) break;
                    table.Add(new ColorEntry(table.Count + 1, names[ni], c, SrgbHex(c)));
                }
                return table;
            }
        }
        throw new InvalidDataException("colour table: ColorDefinitions array not found in game data");
    }

    private static string SrgbHex(float[] linear)
    {
        static int Enc(float v)
        {
            v = Math.Clamp(v, 0f, 1f);
            var s = v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1 / 2.4f) - 0.055f;
            return (int)MathF.Round(s * 255f);
        }
        return $"#{Enc(linear[0]):X2}{Enc(linear[1]):X2}{Enc(linear[2]):X2}";
    }
}
