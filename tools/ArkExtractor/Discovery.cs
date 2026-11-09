using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Assets;
using CUE4Parse.UE4.IO.Objects;

namespace ArkExtractor;

/// <summary>
/// Everything one extraction needs, as explicit package paths
/// ("ShooterGame/Content/...", no extension). Produced by discovery from a dino
/// name, or from a legacy profile JSON.
/// </summary>
public sealed record ExtractPlan(
    string Name,
    string MeshPath,
    string SkeletonPath,
    IReadOnlyList<string> TexturePaths,
    IReadOnlyList<string> MaterialPaths,
    IReadOnlyList<string> AnimationPaths);

/// <summary>
/// Finds a dino's assets by walking package import tables, which stay readable
/// even where ASA's unversioned properties do not:
///   Character BP → skeletal mesh (+ colour set),
///   mesh → skeleton + material instances,
///   material instance → textures + master material,
///   AnimSequence packages under the dino folder that import the skeleton.
/// </summary>
public static class Discovery
{
    public const string ContentRoot = "ShooterGame/Content/";

    public sealed record TextureInfo(string Name, string Path, string Role, string? Parameter);

    public sealed record MaterialInfo(string Name, string Path, string? Master, string BlendMode, List<TextureInfo> Textures, Dictionary<string, float> Scalars);

    public sealed record Manifest(
        string Name,
        string CharacterBp,
        string Mesh,
        List<string> OtherMeshes,
        string Skeleton,
        string? ColorSet,
        List<MaterialInfo> Materials,
        List<string> Animations,
        List<string> Warnings);

    // ------------------------------------------------------------------ paths

    /// <summary>"/Game/X/Y" → "ShooterGame/Content/X/Y".</summary>
    public static string FromGamePath(string gamePath) =>
        gamePath.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase) ? ContentRoot + gamePath["/Game/".Length..] : gamePath.TrimStart('/');

    /// <summary>"ShooterGame/Content/X/Y" → "/Game/X/Y".</summary>
    public static string ToGamePath(string path) =>
        path.StartsWith(ContentRoot, StringComparison.OrdinalIgnoreCase) ? "/Game/" + path[ContentRoot.Length..] : path;

    public static string Stem(string path) => path[(path.LastIndexOf('/') + 1)..];

    private static string Dir(string path) => path[..path.LastIndexOf('/')];

    // --------------------------------------------------------------- packages

    private static IoPackage? LoadHeader(DefaultFileProvider provider, string path)
    {
        try { return provider.LoadPackage($"{path}.uasset") as IoPackage; }
        catch { return null; }
    }

    /// <summary>Class names of a package's exports, read from the export map (no export is deserialized).</summary>
    public static string[] ExportClasses(IoPackage pkg) =>
        pkg.ExportMap.Select(e => pkg.ResolveObjectIndex(e.ClassIndex)?.Name.Text ?? "?").ToArray();

    private static List<(string Path, string[] Classes)> Imports(IoPackage pkg) =>
        pkg.ImportedPackages.Value
            .Where(ip => ip != null)
            .Select(ip => (FromGamePath(ip!.Name), ExportClasses(ip)))
            .ToList();

    // -------------------------------------------------------------- discovery

    /// <summary>Resolves a dino name ("Dodo") or a Character BP / mesh package path to its manifest.</summary>
    public static Manifest Discover(DefaultFileProvider provider, string input)
    {
        var warnings = new List<string>();
        var bpPath = ResolveCharacterBp(provider, input);
        var bp = LoadHeader(provider, bpPath) ?? throw new InvalidDataException($"cannot read {bpPath}");
        var bpImports = Imports(bp);

        // mesh: prefer the one in the BP's own folder named after the dino
        var meshes = bpImports.Where(i => i.Classes.Contains("SkeletalMesh")).Select(i => i.Path).ToList();
        if (meshes.Count == 0) throw new InvalidDataException($"{bpPath} imports no skeletal mesh");
        var dinoName = Stem(bpPath).Replace("_Character_BP", "", StringComparison.OrdinalIgnoreCase);
        var mesh = meshes
            .OrderByDescending(m => Dir(m).StartsWith(Dir(bpPath), StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(m => Stem(m).Contains(dinoName, StringComparison.OrdinalIgnoreCase))
            .First();
        var otherMeshes = meshes.Where(m => m != mesh).ToList();
        if (otherMeshes.Count > 0) warnings.Add($"BP imports {meshes.Count} skeletal meshes; using {Stem(mesh)} (others: {string.Join(", ", otherMeshes.Select(Stem))})");

        var colorSet = bpImports.Where(i => Stem(i.Path).StartsWith("DinoColorSet_", StringComparison.OrdinalIgnoreCase))
            .Select(i => i.Path).FirstOrDefault();
        if (colorSet == null) warnings.Add("BP imports no DinoColorSet; region colours unavailable");

        var meshPkg = LoadHeader(provider, mesh) ?? throw new InvalidDataException($"cannot read {mesh}");
        var meshImports = Imports(meshPkg);
        var skeleton = meshImports.Where(i => i.Classes.Contains("Skeleton")).Select(i => i.Path).SingleOrDefault()
                       ?? throw new InvalidDataException($"{mesh} imports no skeleton");

        var materials = meshImports
            .Where(i => i.Classes.Any(c => c.StartsWith("MaterialInstance") || c == "Material"))
            .Select(i => DescribeMaterial(provider, i.Path, warnings))
            .ToList();

        var animations = FindAnimations(provider, bpPath, skeleton, bpImports);
        if (animations.Count == 0) warnings.Add("no animation sequences found for this skeleton");

        return new Manifest(dinoName.ToLowerInvariant(), bpPath, mesh, otherMeshes, skeleton, colorSet, materials, animations, warnings);
    }

    private static string ResolveCharacterBp(DefaultFileProvider provider, string input)
    {
        if (input.Contains('/'))
        {
            var path = FromGamePath(input.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase) ? input[..^7] : input);
            if (!provider.Files.ContainsKey($"{path}.uasset")) throw new FileNotFoundException($"no package {path}");
            return path;
        }

        var file = $"/{input}_Character_BP.uasset";
        var hits = provider.Files.Keys
            .Where(k => k.EndsWith(file, StringComparison.OrdinalIgnoreCase) && k.Contains("/Dinos/", StringComparison.OrdinalIgnoreCase))
            .Select(k => k[..^7])
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (hits.Count == 0) throw new FileNotFoundException($"no */Dinos/*/{input}_Character_BP found; pass the BP path explicitly");
        if (hits.Count == 1) return hits[0];
        // the base game's copy wins over DLC/mod copies of the same name
        var baseGame = hits.Where(h => h.StartsWith($"{ContentRoot}PrimalEarth/", StringComparison.OrdinalIgnoreCase)).ToList();
        if (baseGame.Count == 1) return baseGame[0];
        throw new InvalidDataException($"ambiguous dino '{input}', pass one path explicitly:\n  {string.Join("\n  ", hits)}");
    }

    private static MaterialInfo DescribeMaterial(DefaultFileProvider provider, string path, List<string> warnings)
    {
        var pkg = LoadHeader(provider, path);
        if (pkg == null)
        {
            warnings.Add($"material {Stem(path)}: package unreadable");
            return new MaterialInfo(Stem(path), path, null, "opaque", [], []);
        }
        var imports = Imports(pkg);
        var master = imports.Where(i => i.Classes.Any(c => c.StartsWith("MaterialInstance") || c == "Material"))
            .Select(i => i.Path).FirstOrDefault();
        // Texture parameters (name -> texture) are authoritative for roles; the master
        // materials name them consistently ("Albedo Map", "Fur Opacity", ...). Imported
        // textures that are not parameters (shared swatches etc.) are kept as evidence but
        // marked unused when the instance has parameters; engine defaults are skipped.
        var parameters = ReadTextureParameters(provider, path, pkg);
        var byTexture = parameters.GroupBy(kv => kv.Value, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Key, StringComparer.OrdinalIgnoreCase);
        var textures = imports
            .Where(i => i.Classes.Contains("Texture2D") && i.Path.StartsWith(ContentRoot, StringComparison.OrdinalIgnoreCase))
            .Select(i =>
            {
                var param = byTexture.GetValueOrDefault(i.Path);
                var role = param != null ? ParameterRole(param) : parameters.Count > 0 ? "unused" : TextureRole(Stem(i.Path));
                return new TextureInfo(Stem(i.Path), i.Path, role, param);
            })
            .ToList();

        var tag = $"{Stem(path)} {(master != null ? Stem(master) : "")}";
        var blend = Regex.IsMatch(tag, "eye", RegexOptions.IgnoreCase) ? "eye"
                  : Regex.IsMatch(tag, "feather|fur|hair", RegexOptions.IgnoreCase) && textures.Any(t => t.Role == "opacity") ? "masked"
                  : "opaque";
        return new MaterialInfo(Stem(path), path, master, blend, textures, ReadScalarParameters(provider, path, pkg));
    }

    /// <summary>
    /// Scalar parameter overrides of a material instance (e.g. "Base Color Pow"), read
    /// from the raw export bytes: the property parse mislabels ScalarParameterValues and
    /// drops the values. Each record is FMaterialParameterInfo {FName Name, uint8
    /// Association, int32 Index} followed by the float value; global parameters carry
    /// Association 2 and Index -1, which anchors the match.
    /// </summary>
    public static Dictionary<string, float> ReadScalarParameters(DefaultFileProvider provider, string path, IoPackage pkg)
    {
        var result = new Dictionary<string, float>();
        var names = pkg.NameMap.Select(n => n.Name).ToArray();
        var data = provider.Files[$"{path}.uasset"].Read();
        for (var o = 0; o + 17 <= data.Length; o++)
        {
            if (data[o + 8] != 2 || BitConverter.ToInt32(data, o + 9) != -1 || BitConverter.ToInt32(data, o + 4) != 0) continue;
            var ni = BitConverter.ToInt32(data, o);
            if (ni < 0 || ni >= names.Length) continue;
            var v = BitConverter.ToSingle(data, o + 13);
            if (!float.IsFinite(v) || Math.Abs(v) > 1e6) continue;
            result.TryAdd(names[ni], v);
        }
        return result;
    }

    /// <summary>Texture role from the master material's parameter name.</summary>
    public static string ParameterRole(string parameter) => parameter.Trim() switch
    {
        "Albedo Map" or "Fur Diffuse" or "Base Color" or "BaseColor" or "Diffuse" => "base",
        "ColorizationMask" or "_M ProjectedMask" => "regionMask",
        "Normal Map" or "Fur Normal" or "Normal" => "normal",
        "Fur Opacity" or "Opacity" or "Opacity Mask" => "opacity",
        "Material Map" or "_L ProjectedMask" or "Fur PDO" => "packed",
        "_BC ProjectedDarken" => "projectedBase",
        var p when p.StartsWith("Detail Layer", StringComparison.OrdinalIgnoreCase) => "detail",
        _ => "other",
    };

    /// <summary>
    /// Texture parameter overrides of a material instance, read from the raw export bytes
    /// (same record layout as the scalars: FName, Association 2, Index -1, then the value,
    /// here an import index resolving to a texture).
    /// </summary>
    public static Dictionary<string, string> ReadTextureParameters(DefaultFileProvider provider, string path, IoPackage pkg)
    {
        var result = new Dictionary<string, string>();
        var names = pkg.NameMap.Select(n => n.Name).ToArray();
        var data = provider.Files[$"{path}.uasset"].Read();
        for (var o = 0; o + 17 <= data.Length; o++)
        {
            if (data[o + 8] != 2 || BitConverter.ToInt32(data, o + 9) != -1 || BitConverter.ToInt32(data, o + 4) != 0) continue;
            var ni = BitConverter.ToInt32(data, o);
            var value = BitConverter.ToInt32(data, o + 13);
            if (ni < 0 || ni >= names.Length || value >= 0) continue;
            CUE4Parse.UE4.Assets.ResolvedObject? res;
            try { res = pkg.ResolvePackageIndex(new CUE4Parse.UE4.Objects.UObject.FPackageIndex(pkg, value)); }
            catch { continue; }
            if (res?.Class?.Name.Text.Contains("Texture", StringComparison.Ordinal) != true) continue;
            result.TryAdd(names[ni], FromGamePath(res.Package.Name));
        }
        return result;
    }

    /// <summary>Texture role from the ARK naming suffix (fallback when no parameters are readable).</summary>
    public static string TextureRole(string stem)
    {
        var suffix = stem[(stem.LastIndexOf('_') + 1)..].ToLowerInvariant();
        return suffix switch
        {
            "d" or "bc" or "diffuse" or "basecolor" => "base",
            "n" or "normal" => "normal",
            "m" or "mask" => "regionMask",
            "op" or "opacity" or "alpha" => "opacity",
            "e" or "emissive" => "emissive",
            "pdo" or "l" or "layered" or "orm" or "srm" => "packed",
            _ => stem.EndsWith("Layered", StringComparison.OrdinalIgnoreCase) ? "packed" : "other",
        };
    }

    /// <summary>
    /// AnimSequence packages that import the skeleton: everything under the BP's
    /// folder, plus sequences the BP imports from elsewhere. Montages, blend
    /// spaces and other anim assets are excluded by class, not by name.
    /// </summary>
    private static List<string> FindAnimations(DefaultFileProvider provider, string bpPath, string skeleton, List<(string Path, string[] Classes)> bpImports)
    {
        var skeletonId = FPackageId.FromName(ToGamePath(skeleton));
        var folder = Dir(bpPath) + "/";
        var candidates = provider.Files.Keys
            .Where(k => k.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && k.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase))
            .Select(k => k[..^7])
            .Concat(bpImports.Where(i => i.Classes.Contains("AnimSequence")).Select(i => i.Path))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        var result = new List<string>();
        foreach (var path in candidates)
        {
            var pkg = LoadHeader(provider, path);
            if (pkg == null || !ExportClasses(pkg).Contains("AnimSequence")) continue;
            if (!pkg.ImportedPackageIds.Contains(skeletonId)) continue;
            result.Add(path);
        }
        return result.OrderBy(p => Stem(p), StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static ExtractPlan ToPlan(Manifest m) => new(
        m.Name,
        m.Mesh,
        m.Skeleton,
        m.Materials.SelectMany(x => x.Textures).Select(t => t.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
        m.Materials.Select(x => x.Path).ToList(),
        m.Animations);

    // ------------------------------------------------------------- provenance

    public static string Sha256(DefaultFileProvider provider, string path)
    {
        var bytes = provider.Files[$"{path}.uasset"].Read();
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    /// <summary>Steam build id of the installed game, read from its app manifest (null if not found).</summary>
    public static string? SteamBuildId(string gameDir)
    {
        var steamapps = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(gameDir).TrimEnd('/')));
        if (steamapps == null || !Directory.Exists(steamapps)) return null;
        var installDir = Path.GetFileName(Path.GetFullPath(gameDir).TrimEnd('/'));
        foreach (var acf in Directory.GetFiles(steamapps, "appmanifest_*.acf"))
        {
            var text = File.ReadAllText(acf);
            if (!text.Contains($"\"installdir\"\t\t\"{installDir}\"")) continue;
            var m = Regex.Match(text, "\"buildid\"\\s+\"(\\d+)\"");
            return m.Success ? m.Groups[1].Value : null;
        }
        return null;
    }
}
