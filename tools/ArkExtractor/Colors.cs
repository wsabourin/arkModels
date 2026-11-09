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

    public static ColorData Read(DefaultFileProvider provider, string? colorSetPath, string sourceDir)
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
            File.WriteAllText(Path.Combine(sourceDir, $"{Discovery.Stem(colorSetPath)}.json"), raw);
            foreach (var (index, name, entries) in defs.OrderBy(d => d.Index))
            {
                var palette = new List<ColorEntry>();
                foreach (var e in entries)
                    if (byName.TryGetValue(e, out var c)) palette.Add(c);
                    else warnings.Add($"region {index} ({name}): colour '{e}' not in the colour table");
                // a region with no allowed colours is a placeholder ("N/A" on the Megalodon): unused
                if (palette.Count == 0) continue;
                // no natural/default preset is readable from the BP yet → first palette entry
                regions.Add(new Region(index, name, palette, palette.FirstOrDefault(), "firstPaletteEntry"));
            }
        }
        var unused = Enumerable.Range(0, 6).Where(i => regions.All(r => r.Index != i)).ToList();
        return new ColorData(colorSetPath, regions, unused, table, warnings);
    }

    /// <summary>ColorSetDefinitions[i] = {RegionName, ColorEntryNames[]} from the colour set's class default object.</summary>
    private static (string Raw, List<(int Index, string Name, List<string> Entries)> Defs) ReadColorSet(DefaultFileProvider provider, string path)
    {
        var exports = provider.LoadPackage($"{path}.uasset").GetExports().ToList();
        var cdo = exports.FirstOrDefault(e => e.Name.StartsWith("Default__"))
                  ?? throw new InvalidDataException($"{path}: no class default object");
        var raw = JsonConvert.SerializeObject(cdo, Formatting.Indented);
        var props = JObject.Parse(raw)["Properties"] as JObject ?? new JObject();
        var defs = new List<(int, string, List<string>)>();
        foreach (var prop in props.Properties())
        {
            var m = Regex.Match(prop.Name, @"^ColorSetDefinitions(?:\[(\d+)\])?$");
            if (!m.Success) continue;
            var index = m.Groups[1].Success ? int.Parse(m.Groups[1].Value) : 0;
            var name = prop.Value["RegionName"]?.ToString() ?? $"region {index}";
            var entries = (prop.Value["ColorEntryNames"] as JArray)?.Select(x => x.ToString()).ToList() ?? [];
            defs.Add((index, name, entries));
        }
        return (raw, defs);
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
