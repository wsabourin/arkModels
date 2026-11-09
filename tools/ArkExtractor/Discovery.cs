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

    public sealed record MaterialInfo(string Name, string Path, string? Master, string BlendMode, List<TextureInfo> Textures,
        Dictionary<string, float> Scalars, Dictionary<string, float[]> Vectors);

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

    /// <summary>Debug: a package's export classes and its imported packages with their export classes.</summary>
    public static void DumpPackage(DefaultFileProvider provider, string path)
    {
        var pkg = LoadHeader(provider, path) ?? throw new FileNotFoundException(path);
        Console.WriteLine($"{path}");
        for (var i = 0; i < pkg.ExportMap.Length; i++)
        {
            var e = pkg.ExportMap[i];
            Console.WriteLine($"  export {pkg.CreateFNameFromMappedName(e.ObjectName).Text} : {pkg.ResolveObjectIndex(e.ClassIndex)?.Name.Text}"
                              + $" super={pkg.ResolveObjectIndex(e.SuperIndex)?.Name.Text} template={pkg.ResolveObjectIndex(e.TemplateIndex)?.Name.Text}");
        }
        foreach (var (p, classes) in Imports(pkg))
            Console.WriteLine($"  import {p} [{string.Join(",", classes.Distinct())}]");
    }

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

        // A subclass BP (Wyvern_Character_BP_Fire) often inherits its mesh / colour set from
        // a parent character BP (Wyvern_Character_BP_Base) instead of importing them itself:
        // walk up the imported *_Character_BP* blueprints, nearest first.
        var lineage = new List<(string Path, List<(string Path, string[] Classes)> Imports)> { (bpPath, bpImports) };
        for (var depth = 0; depth < 4; depth++)
        {
            // the creature's own parent, never the generic root every creature extends
            // (Dino_Character_BP imports only generic colour sets and no mesh)
            var current = lineage[^1].Imports;
            var parent = current
                .Where(i => i.Classes.Contains("BlueprintGeneratedClass")
                            && Stem(i.Path).Contains("_Character_BP", StringComparison.OrdinalIgnoreCase)
                            && !Stem(i.Path).Equals("Dino_Character_BP", StringComparison.OrdinalIgnoreCase)
                            && lineage.All(l => !l.Path.Equals(i.Path, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(i => Dir(i.Path).Equals(Dir(lineage[^1].Path), StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();
            if (parent.Path == null || LoadHeader(provider, parent.Path) is not { } parentPkg) break;
            lineage.Add((parent.Path, Imports(parentPkg)));
        }
        List<(string Path, string[] Classes)> FirstWith(Func<(string Path, string[] Classes), bool> pred) =>
            lineage.Select(l => l.Imports.Where(pred).ToList()).FirstOrDefault(x => x.Count > 0) ?? [];

        // mesh: prefer the one in the BP's own folder named after the dino
        var meshes = FirstWith(i => i.Classes.Contains("SkeletalMesh")).Select(i => i.Path).ToList();
        if (meshes.Count == 0)
            throw new InvalidDataException($"{bpPath} imports no skeletal mesh (checked {string.Join(" -> ", lineage.Select(l => Stem(l.Path)))})");
        if (lineage.Count > 1 && !bpImports.Any(i => i.Classes.Contains("SkeletalMesh")))
            warnings.Add($"mesh inherited through {string.Join(" -> ", lineage.Select(l => Stem(l.Path)))}");
        var dinoName = Stem(bpPath).Replace("_Character_BP", "", StringComparison.OrdinalIgnoreCase);
        var mesh = meshes
            .OrderByDescending(m => Dir(m).StartsWith(Dir(bpPath), StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(m => Stem(m).Contains(dinoName, StringComparison.OrdinalIgnoreCase))
            .First();
        var otherMeshes = meshes.Where(m => m != mesh).ToList();
        if (otherMeshes.Count > 0) warnings.Add($"BP imports {meshes.Count} skeletal meshes; using {Stem(mesh)} (others: {string.Join(", ", otherMeshes.Select(Stem))})");

        // colour sets are named DinoColorSet_X, SE_DinoColorSet_X, CI_DinoColorSet_X_M, ...;
        // the nearest blueprint that names one wins (generic sets are never inherited)
        var colorSets = FirstWith(i => Stem(i.Path).Contains("DinoColorSet", StringComparison.OrdinalIgnoreCase)
                                       && !Stem(i.Path).Contains("Generic", StringComparison.OrdinalIgnoreCase))
            .Select(i => i.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var colorSet = colorSets.FirstOrDefault();
        if (colorSets.Count > 1) warnings.Add($"several colour sets ({string.Join(", ", colorSets.Select(Stem))}); using {Stem(colorSet!)}");
        if (colorSet == null) warnings.Add("BP imports no DinoColorSet; region colours unavailable");

        var meshPkg = LoadHeader(provider, mesh) ?? throw new InvalidDataException($"cannot read {mesh}");
        var meshImports = Imports(meshPkg);
        var skeleton = meshImports.Where(i => i.Classes.Contains("Skeleton")).Select(i => i.Path).SingleOrDefault()
                       ?? throw new InvalidDataException($"{mesh} imports no skeleton");

        var materials = meshImports
            .Where(i => i.Classes.Any(c => c.StartsWith("MaterialInstance") || c == "Material"))
            .Select(i => DescribeMaterial(provider, i.Path, warnings))
            .ToList();

        // clips live next to the BP, a parent BP or the skeleton (Crystal Wyverns reuse the
        // Scorched Earth Wyvern skeleton and its animations)
        var animFolders = lineage.Select(l => Dir(l.Path)).Append(Dir(skeleton)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var animations = FindAnimations(provider, animFolders, skeleton, lineage.SelectMany(l => l.Imports).ToList());
        if (animations.Count == 0) warnings.Add("no animation sequences found for this skeleton");

        return new Manifest(dinoName.ToLowerInvariant(), bpPath, mesh, otherMeshes, skeleton, colorSet, materials, animations, warnings);
    }

    // ------------------------------------------------------------------ listing

    public sealed record Creature(string Name, string BuildArg, string Area, string Folder, string Path, string? Variant);

    private static readonly (Regex Pattern, string Reason)[] VariantRules =
    [
        (new Regex(@"^Ghost_", RegexOptions.IgnoreCase), "Ghost"),
        (new Regex(@"^Bone_", RegexOptions.IgnoreCase), "Bone"),
        (new Regex(@"^Mega(?=[A-Z])", RegexOptions.IgnoreCase), "Alpha (Mega)"), // MegaRex, MEgaMegalodon; not Megalodon
        (new Regex(@"^MEga|^Mega_", RegexOptions.None), "Alpha (Mega)"),
        (new Regex(@"Alpha", RegexOptions.IgnoreCase), "Alpha"),
        (new Regex(@"Bionic|^Tek|_Tek", RegexOptions.IgnoreCase), "Tek"),
        (new Regex(@"Aberrant", RegexOptions.IgnoreCase), "Aberrant"),
        (new Regex(@"^Zomb|Zombie", RegexOptions.IgnoreCase), "Zombie"),
        (new Regex(@"Corrupt", RegexOptions.IgnoreCase), "Corrupted"),
        (new Regex(@"Brute", RegexOptions.IgnoreCase), "Brute"),
        (new Regex(@"Boss|Gauntlet", RegexOptions.IgnoreCase), "Boss"),
        (new Regex(@"Minion|Summoned", RegexOptions.IgnoreCase), "Minion/summon"),
        (new Regex(@"Chibi", RegexOptions.IgnoreCase), "Chibi"),
        (new Regex(@"Polar|Elemental|Eden", RegexOptions.IgnoreCase), "Event/biome variant"),
        (new Regex(@"_(Escort|Hunt|HuntFollower|Retrieve|RetrieveNonTarget|Race|Basketball)(_|$)", RegexOptions.IgnoreCase), "Genesis mission"),
        (new Regex(@"^(Ocean|Snow|Volcano|Bog)_", RegexOptions.IgnoreCase), "Genesis mission biome variant"),
        (new Regex(@"Thrall|^Pirate_", RegexOptions.IgnoreCase), "NPC (thrall/pirate)"),
        (new Regex(@"Rockwell|_Gen2$", RegexOptions.IgnoreCase), "Genesis 2 variant"),
        (new Regex(@"_?Base$", RegexOptions.IgnoreCase), "abstract parent BP"),
        (new Regex(@"_(Aggressive|Large|OasisaurTaming|InitialBuryOnly|Surface|CheatImpregnate)(_|$)", RegexOptions.IgnoreCase), "behaviour variant"),
    ];

    /// <summary>
    /// Every creature Character BP under a Dinos folder. BuildArg is what build_dino.sh
    /// accepts: the short name when it resolves to this exact BP, otherwise the full path
    /// (e.g. Wyvern_Character_BP_Fire). Variant is a name-based guess with its reason.
    /// </summary>
    public static List<Creature> ListCreatures(DefaultFileProvider provider)
    {
        var rx = new Regex(@"^ShooterGame/Content/(?<area>.+?)/Dinos/(?<folder>.+)/(?<file>[^/]*_Character_BP[^/]*)\.uasset$", RegexOptions.IgnoreCase);
        var result = new List<Creature>();
        var matches = provider.Files.Keys.Select(k => (Key: k, M: rx.Match(k))).Where(x => x.M.Success).ToList();
        // plain <Name>_Character_BP per folder: a suffixed BP next to one extends it (variant);
        // a suffixed BP without one is a creature of its own (Ceratosaurus_Character_BP_ASA,
        // Wyvern_Character_BP_Ash)
        var plain = matches.Where(x => x.M.Groups["file"].Value.EndsWith("_Character_BP", StringComparison.OrdinalIgnoreCase))
            .Select(x => Dir(x.Key) + "/" + x.M.Groups["file"].Value.ToLowerInvariant())
            .ToHashSet();
        foreach (var (key, m) in matches)
        {
            var file = m.Groups["file"].Value;
            var path = key[..^7];
            var name = Regex.Replace(file, "_Character_BP", "", RegexOptions.IgnoreCase);
            var buildArg = path;
            try { if (ResolveCharacterBp(provider, name).Equals(path, StringComparison.OrdinalIgnoreCase)) buildArg = name; }
            catch (Exception e) when (e is FileNotFoundException or InvalidDataException) { }
            string? variant = VariantRules.FirstOrDefault(r => r.Pattern.IsMatch(name)).Reason;
            var sub = Regex.Match(file, "^(?<base>.+_Character_BP)_.+$", RegexOptions.IgnoreCase);
            if (variant == null && sub.Success && plain.Contains(Dir(key) + "/" + sub.Groups["base"].Value.ToLowerInvariant()))
                variant = $"subclass of {sub.Groups["base"].Value}";
            result.Add(new Creature(name, buildArg, m.Groups["area"].Value, m.Groups["folder"].Value, path, variant));
        }
        return result.OrderBy(c => c.Area, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string ResolveCharacterBp(DefaultFileProvider provider, string input)
    {
        if (input.Contains('/'))
        {
            var path = FromGamePath(input.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase) ? input[..^7] : input);
            if (!provider.Files.ContainsKey($"{path}.uasset")) throw new FileNotFoundException($"no package {path}");
            return path;
        }

        // "<Name>" -> <Name>_Character_BP; "<Name>_<Suffix>" -> <Name>_Character_BP_<Suffix>
        // when no plain BP matches (Wyvern_Fire, Ceratosaurus_ASA)
        var candidates = new List<string> { $"/{input}_Character_BP.uasset" };
        for (var i = input.IndexOf('_'); i > 0; i = input.IndexOf('_', i + 1))
            candidates.Add($"/{input[..i]}_Character_BP_{input[(i + 1)..]}.uasset");
        List<string> hits = [];
        foreach (var file in candidates)
        {
            hits = provider.Files.Keys
                .Where(k => k.EndsWith(file, StringComparison.OrdinalIgnoreCase) && k.Contains("/Dinos/", StringComparison.OrdinalIgnoreCase))
                .Select(k => k[..^7])
                .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (hits.Count > 0) break;
        }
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
            return new MaterialInfo(Stem(path), path, null, "opaque", [], [], []);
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
        return new MaterialInfo(Stem(path), path, master, blend, textures, ReadScalarParameters(provider, path, pkg), ReadRegionColors(provider, path, pkg));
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

    /// <summary>
    /// The instance's region colour vectors Color0..Color5 (FLinearColor, linear RGBA): the
    /// colour each dye region shows when no dye is applied, i.e. the game's own default.
    /// Same record layout as the scalars, followed by four floats.
    /// </summary>
    public static Dictionary<string, float[]> ReadRegionColors(DefaultFileProvider provider, string path, IoPackage pkg)
    {
        var result = new Dictionary<string, float[]>();
        var names = pkg.NameMap.Select(n => n.Name).ToArray();
        var data = provider.Files[$"{path}.uasset"].Read();
        for (var o = 0; o + 29 <= data.Length; o++)
        {
            if (data[o + 8] != 2 || BitConverter.ToInt32(data, o + 9) != -1 || BitConverter.ToInt32(data, o + 4) != 0) continue;
            var ni = BitConverter.ToInt32(data, o);
            if (ni < 0 || ni >= names.Length || !Regex.IsMatch(names[ni], @"^Color[0-5]$")) continue;
            var c = Enumerable.Range(0, 4).Select(k => BitConverter.ToSingle(data, o + 13 + 4 * k)).ToArray();
            if (c.Any(x => !float.IsFinite(x) || x < 0 || x > 50)) continue;
            result.TryAdd(names[ni], c);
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
    private static List<string> FindAnimations(DefaultFileProvider provider, List<string> folders, string skeleton, List<(string Path, string[] Classes)> bpImports)
    {
        var skeletonId = FPackageId.FromName(ToGamePath(skeleton));
        var prefixes = folders.Select(f => f + "/").ToList();
        var candidates = provider.Files.Keys
            .Where(k => k.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase) && prefixes.Any(f => k.StartsWith(f, StringComparison.OrdinalIgnoreCase)))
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
