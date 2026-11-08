using System.Text.Json;
using System.Text.RegularExpressions;

namespace ArkExtractor;

/// <summary>
/// Declarative per-dino extraction profile (see config/raptor.json).
/// Paths are package paths relative to the game content root, without extension.
/// </summary>
public sealed class DinoProfile
{
    public required string Name { get; init; }
    public required string Root { get; init; }
    public required string Mesh { get; init; }
    public required string Skeleton { get; init; }
    public AnimSection? Animations { get; init; }
    public List<AssetSection> Textures { get; init; } = [];
    public List<AssetSection> Materials { get; init; } = [];

    public string AssetPath(string dir, string asset) =>
        string.IsNullOrEmpty(dir) ? $"{Root}/{asset}" : $"{Root}/{dir}/{asset}";

    public sealed class AnimSection
    {
        public string Dir { get; init; } = "";
        public List<string> Include { get; init; } = ["*"];
        public List<string> Exclude { get; init; } = [];
    }

    public sealed class AssetSection
    {
        public string Dir { get; init; } = "";
        public List<string> Include { get; init; } = ["*"];
    }

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static DinoProfile Load(string path) =>
        JsonSerializer.Deserialize<DinoProfile>(File.ReadAllText(path), JsonOpts)
        ?? throw new InvalidDataException($"Could not parse profile {path}");

    /// <summary>Case-insensitive glob match over the file stem, '*' only.</summary>
    public static bool Matches(string stem, IEnumerable<string> patterns)
    {
        foreach (var p in patterns)
        {
            var rx = "^" + Regex.Escape(p).Replace("\\*", ".*") + "$";
            if (Regex.IsMatch(stem, rx, RegexOptions.IgnoreCase)) return true;
        }
        return false;
    }
}
