using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Assets;
using CUE4Parse.UE4.IO.Objects;
using CUE4Parse.UE4.Objects.UObject;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;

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
        List<string> Warnings,
        List<string> MaterialSlots,
        string? MeshFrom = null); // the lineage BP the mesh was inherited from (null: the BP's own)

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

    /// <summary>Package paths a package imports (empty when unreadable).</summary>
    public static List<string> ImportedPaths(DefaultFileProvider provider, string path) =>
        LoadHeader(provider, path) is { } pkg ? Imports(pkg).Select(i => i.Path).ToList() : [];

    /// <summary>
    /// The mesh's material per slot, in slot order (the order of the GLB's material slots).
    /// CUE4Parse leaves SkeletalMaterials empty for some ASA meshes (Bison, Helicoprion), and
    /// the exporter then names the slots MaterialSlot_N; the cooked bytes still hold the array:
    /// int32 count, then per slot a 44-byte record starting with the material's import index
    /// and the slot FName. The reader accepts only a count followed by exactly that many
    /// records whose imports are this mesh's material packages, and it must be unique; when
    /// CUE4Parse does resolve the slots the two must agree.
    /// </summary>
    public static List<string> MaterialSlots(DefaultFileProvider provider, string meshPath, List<string> materialPaths)
    {
        const int record = 44;
        var pkg = provider.LoadPackage($"{meshPath}.uasset") as IoPackage ?? throw new InvalidDataException($"cannot read {meshPath}");
        var data = provider.Files[$"{meshPath}.uasset"].Read();
        var names = pkg.NameMap.Length;
        var materialStems = materialPaths.Select(Stem).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string? MaterialAt(int i)
        {
            var idx = BitConverter.ToInt32(data, i);
            var name = BitConverter.ToInt32(data, i + 4);
            var number = BitConverter.ToInt32(data, i + 8);
            if (idx >= 0 || idx < -4096 || name < 0 || name >= names || number < 0 || number > 1000) return null;
            var stem = pkg.ResolvePackageIndex(new FPackageIndex(pkg, idx))?.Name.Text;
            return stem != null && materialStems.Contains(stem) ? stem : null;
        }
        var found = new List<(int Offset, List<string> Slots)>();
        for (var i = 0; i + 4 + record <= data.Length; i++)
        {
            var count = BitConverter.ToInt32(data, i);
            if (count < 1 || count > 64 || i + 4 + count * record > data.Length) continue;
            var slots = new List<string>();
            for (var k = 0; k < count; k++)
            {
                if (MaterialAt(i + 4 + k * record) is not { } m) break;
                slots.Add(m);
            }
            if (slots.Count == count) found.Add((i, slots));
        }
        var distinct = found.Select(f => string.Join("|", f.Slots)).Distinct().ToList();
        if (distinct.Count == 0)
            throw new InvalidDataException($"{meshPath}: material slot array not found in the raw bytes");
        if (distinct.Count > 1)
            throw new InvalidDataException($"{meshPath}: several different material slot arrays in the raw bytes: {string.Join(" / ", distinct)}");
        var result = found[0].Slots;
        try
        {
            var parsed = provider.LoadPackageObject<USkeletalMesh>(meshPath).SkeletalMaterials
                .Select(sm => sm.MaterialInterface?.Name).ToList();
            // compared as distinct materials in order (the parse lists a material used by two
            // slots once: Exosuit body, Crystal Wyvern); a parse that stops early (Spider-Small:
            // 2 of 3 slots) is truncated, not contradicting
            var rawDistinct = result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var parsedDistinct = parsed.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (parsed.Count > 0 && !(parsedDistinct.Count <= rawDistinct.Count &&
                                      parsedDistinct.SequenceEqual(rawDistinct.Take(parsedDistinct.Count), StringComparer.OrdinalIgnoreCase)))
                throw new InvalidDataException($"{meshPath}: raw material slots [{string.Join(", ", result)}] disagree with the property parse [{string.Join(", ", parsed)}]");
        }
        catch (InvalidDataException) { throw; }
        catch (Exception) { /* property parse unavailable: the raw read stands */ }
        return result;
    }

    /// <summary>A package's cooked size (export data plus bulk and optional bulk data).</summary>
    private static long PackageBytes(DefaultFileProvider provider, string path) =>
        new[] { ".uasset", ".ubulk", ".uptnl" }
            .Sum(ext => provider.Files.TryGetValue(path + ext, out var f) ? f.Size : 0L);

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
            // a parent character BP is recognised by structure, not name: an imported
            // blueprint class carrying a dino mesh component (Ant_Character_Base,
            // Jugbug_Character_BaseBP, Wyvern_Character_BP_Base)
            var parent = current
                .Where(i => i.Classes.Contains("BlueprintGeneratedClass")
                            && i.Classes.Contains("PrimalDinoMeshComponent")
                            && !Stem(i.Path).Equals("Dino_Character_BP", StringComparison.OrdinalIgnoreCase)
                            && lineage.All(l => !l.Path.Equals(i.Path, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(i => Dir(i.Path).Equals(Dir(lineage[^1].Path), StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();
            if (parent.Path == null || LoadHeader(provider, parent.Path) is not { } parentPkg) break;
            lineage.Add((parent.Path, Imports(parentPkg)));
        }
        List<(string Path, string[] Classes)> FirstWith(Func<(string Path, string[] Classes), bool> pred) =>
            lineage.Select(l => l.Imports.Where(pred).ToList()).FirstOrDefault(x => x.Count > 0) ?? [];

        // mesh candidates from the whole lineage, nearest first: a subclass that imports only a
        // saddle or gear (Boaratos_BOSS: its saddle; ScrapGolem_ClubARK: a hat) must not hide
        // its parent's body mesh. The ordering below decides: animated first, then nearest.
        var meshes = lineage.SelectMany(l => l.Imports.Where(i => i.Classes.Contains("SkeletalMesh")).Select(i => i.Path))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        int Level(string m) => lineage.FindIndex(l => l.Imports.Any(i => i.Path.Equals(m, StringComparison.OrdinalIgnoreCase)));
        if (meshes.Count == 0)
        {
            // No mesh import anywhere in the chain (IceKaiju loads its mesh at runtime), but
            // the BP imports its clips and montages, and those name the skeleton: the mesh is
            // the skeletal mesh in the creature's folders built on that skeleton.
            var animPkgs = lineage.SelectMany(l => l.Imports)
                .Where(i => i.Classes.Contains("AnimSequence") || i.Classes.Contains("AnimMontage"))
                .Select(i => i.Path).Distinct().Take(20);
            var skeletons = animPkgs.SelectMany(a => LoadHeader(provider, a) is { } ap ? Imports(ap) : [])
                .Where(i => i.Classes.Contains("Skeleton")).Select(i => i.Path)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (skeletons.Count > 0)
            {
                // only the creature's own folders: never the skeleton's (a swarm that imports
                // human clips found Human_Male_TPV and 60 hair/armour meshes there, minutes per
                // lookup) nor the generic templates in CoreBlueprints
                var roots = lineage.Select(l => Dir(l.Path))
                    .Where(d => !d.Contains("/CoreBlueprints", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase).Select(d => d + "/").ToList();
                meshes = provider.Files.Keys
                    .Where(k => k.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)
                                && roots.Any(r => k.StartsWith(r, StringComparison.OrdinalIgnoreCase)))
                    .Select(k => k[..^7])
                    .Where(k => LoadHeader(provider, k) is { } mp
                                && ExportClasses(mp).Contains("SkeletalMesh")
                                && Imports(mp).Any(i => skeletons.Contains(i.Path, StringComparer.OrdinalIgnoreCase)))
                    .ToList();
                if (meshes.Count > 0)
                    warnings.Add($"BP imports no mesh; found {string.Join(", ", meshes.Select(Stem))} by the skeleton of its clips ({string.Join(", ", skeletons.Select(Stem))})");
            }
        }
        if (meshes.Count == 0)
            throw new InvalidDataException($"{bpPath} imports no skeletal mesh (checked {string.Join(" -> ", lineage.Select(l => Stem(l.Path)))})");

        var dinoName = CreatureName(bpPath);
        // A BP also imports saddle, platform and turret meshes (Oasisaur_Platform_Skel,
        // SK_SpaceWhale_Turret_TPV). The creature's mesh is the one whose skeleton the
        // creature's clips are built for: most animation sequences wins; folder and name
        // only break ties.
        var allImports = lineage.SelectMany(l => l.Imports).ToList();
        (string? Skeleton, List<string> Anims) Rig(string m)
        {
            var mp = LoadHeader(provider, m);
            var sk = mp == null ? null : Imports(mp).Where(i => i.Classes.Contains("Skeleton")).Select(i => i.Path).FirstOrDefault();
            if (sk == null) return (null, []);
            var folders = lineage.Select(l => Dir(l.Path)).Append(Dir(sk)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return (sk, FindAnimations(provider, folders, sk, allImports));
        }
        var rigs = meshes.ToDictionary(m => m, Rig, StringComparer.OrdinalIgnoreCase);
        // Meshes on the same skeleton tie on clips (IceKaiju, IceKaijuSaddle,
        // SK_IceKaiju_SpawnIn): saddles and effect variants add words to the creature's name,
        // so the exact name, then the name contained, then the shortest name wins.
        static string Core(string m) => Regex.Replace(Stem(m), @"^SK_|_Skel(etalMesh)?$", "", RegexOptions.IgnoreCase);
        var mesh = meshes
            // animated before unanimated (a saddle or hat has no clips), then the nearest BP
            // (Desmodus' own mesh over its parent Tapejara's, which has more clips), then the
            // most clips within that BP
            .OrderByDescending(m => rigs[m].Anims.Count > 0)
            .ThenBy(m => Level(m) < 0 ? int.MaxValue : Level(m))
            .ThenByDescending(m => rigs[m].Anims.Count)
            .ThenByDescending(m => Core(m).Equals(dinoName, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(m => Core(m).Contains(dinoName, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(m => Dir(m).StartsWith(Dir(bpPath), StringComparison.OrdinalIgnoreCase))
            // then structure: the creature's body outweighs gear on the same skeleton
            // (Direbear_LL: SK_BearHarness and Direbear_New, 49 clips each, neither name
            // matching; the shortest name picked the harness)
            // a name extending another candidate's is a variant of it (Hyaenodon_Anime of
            // Hyaenodon, IceKaijuSaddle of IceKaiju)
            .ThenBy(m => meshes.Any(o => o != m && Core(m).Length > Core(o).Length &&
                                         Core(m).StartsWith(Core(o), StringComparison.OrdinalIgnoreCase)))
            .ThenByDescending(m => PackageBytes(provider, m))
            .ThenBy(m => Core(m).Length)
            .First();
        if (Level(mesh) > 0)
            warnings.Add($"mesh inherited through {string.Join(" -> ", lineage.Take(Level(mesh) + 1).Select(l => Stem(l.Path)))}");
        var otherMeshes = meshes.Where(m => m != mesh).ToList();
        if (otherMeshes.Count > 0)
            warnings.Add($"BP imports {meshes.Count} skeletal meshes; using {Stem(mesh)} ({rigs[mesh].Anims.Count} clips; others: " +
                         string.Join(", ", otherMeshes.Select(m => $"{Stem(m)} {rigs[m].Anims.Count} clips")) + ")");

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
        var skeleton = rigs[mesh].Skeleton ?? throw new InvalidDataException($"{mesh} imports no skeleton");

        var materials = meshImports
            .Where(i => i.Classes.Any(c => c.StartsWith("MaterialInstance") || c == "Material"))
            .Select(i => DescribeMaterial(provider, i.Path, warnings))
            .ToList();

        // clips live next to the BP, a parent BP or the skeleton (Crystal Wyverns reuse the
        // Scorched Earth Wyvern skeleton and its animations)
        var animations = rigs[mesh].Anims;
        if (animations.Count == 0) warnings.Add("no animation sequences found for this skeleton");

        // the slot array is only needed when the exporter cannot name the GLB slots
        // (build_blend fails then if it is missing); a creature without it builds normally
        List<string> slots;
        try
        {
            slots = MaterialSlots(provider, mesh, materials.Select(x => x.Path).ToList());
            var unused = materials.Where(x => !slots.Contains(x.Name, StringComparer.OrdinalIgnoreCase)).Select(x => x.Name).ToList();
            if (unused.Count > 0) warnings.Add($"mesh imports material(s) no slot uses: {string.Join(", ", unused)} (skipped)");
        }
        catch (InvalidDataException ex)
        {
            slots = [];
            warnings.Add($"material slot order unavailable ({ex.Message}); only needed if the mesh's slots are unnamed");
        }
        return new Manifest(dinoName.ToLowerInvariant(), bpPath, mesh, otherMeshes, skeleton, colorSet, materials, animations, warnings, slots,
                            Level(mesh) > 0 ? lineage[Level(mesh)].Path : null);
    }

    // ------------------------------------------------------------------ listing

    public sealed record Creature(string Name, string BuildArg, string Area, string Folder, string Path, string? Variant, string? Parent = null);

    private static readonly (Regex Pattern, string Reason)[] VariantRules =
    [
        (new Regex(@"^Ghost_", RegexOptions.IgnoreCase), "Ghost"),
        (new Regex(@"^Bone_", RegexOptions.IgnoreCase), "Bone"),
        (new Regex(@"^Mega(?=[A-Z])", RegexOptions.None), "Alpha (Mega)"), // MegaRex, MegaRaptor; case-sensitive, or [A-Z] matches Megalodon / Megatherium
        (new Regex(@"^MEga|^Mega_", RegexOptions.None), "Alpha (Mega)"),
        (new Regex(@"Alpha", RegexOptions.IgnoreCase), "Alpha"),
        (new Regex(@"Bionic|^Tek|_Tek", RegexOptions.IgnoreCase), "Tek"),
        (new Regex(@"Aberrant", RegexOptions.IgnoreCase), "Aberrant"),
        (new Regex(@"^Zomb|Zombie", RegexOptions.IgnoreCase), "Zombie"),
        (new Regex(@"Corrupt", RegexOptions.IgnoreCase), "Corrupted"),
        (new Regex(@"Brute", RegexOptions.IgnoreCase), "Brute"),
        // bosses are built once (docs/PLAN-registry.md §5): the difficulty copies are variants
        (new Regex(@"_(Easy|Med|Medium|Hard)$", RegexOptions.IgnoreCase), "boss difficulty copy"),
        (new Regex(@"Gauntlet", RegexOptions.IgnoreCase), "Gauntlet mission"),
        (new Regex(@"Taming$", RegexOptions.IgnoreCase), "taming-event copy"),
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
    /// The creature's short name from its BP path: "_Character_BP" removed (Raptor,
    /// Wyvern_Fire from Wyvern_Character_BP_Fire; unchanged for every creature listed before
    /// the registry), else a "_Char"/"_Character" part and a trailing "_BP" (Pteroteuthis
    /// from Pteroteuthis_Char_BP, Lamprey from Lamprey_Character).
    /// </summary>
    public static string CreatureName(string bpPath)
    {
        var stem = Stem(bpPath);
        if (stem.Contains("_Character_BP", StringComparison.OrdinalIgnoreCase))
            return stem.Replace("_Character_BP", "", StringComparison.OrdinalIgnoreCase);
        var name = Regex.Replace(stem, @"_Char(acter)?(?=_|$)", "", RegexOptions.IgnoreCase);
        return Regex.Replace(name, @"_?BP$", "", RegexOptions.IgnoreCase);
    }

    /// <summary>
    /// Every creature blueprint in the asset registry (native parent PrimalDinoCharacter),
    /// classified: Variant is null for a base creature, else the reason (docs/PLAN-registry.md §5):
    /// /Game/Mods/ out of scope; name labels (Ghost, Alpha, Tek, mission copies, boss
    /// difficulty copies, taming-event copies, …); a subclass of a creature that imports its
    /// own mesh is a variant of it ("subclass of X"). BuildArg is what build_dino.sh accepts:
    /// the short name when it resolves to this exact BP, otherwise the full path.
    /// </summary>
    public static List<Creature> ListCreatures(DefaultFileProvider provider)
    {
        var registry = Registry.Load(provider);
        var label = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var bp in registry.Creatures.Values)
        {
            var name = CreatureName(bp.Path);
            label[bp.Path] = bp.Path.StartsWith($"{ContentRoot}Mods/", StringComparison.OrdinalIgnoreCase)
                ? "out of scope: Mods"
                : VariantRules.FirstOrDefault(r => r.Pattern.IsMatch(name)).Reason;
        }
        // Blueprint inheritance is not variance: Deinonychus extends Raptor, Maelizard extends
        // MilkGlider, Desmodus extends Tapejara, each with its own mesh. A subclass is a variant
        // of its parent only when the parent is a creature in its own right (unlabelled, with a
        // mesh; Dino_Character_BP and abstract _Base parents are not) and the subclass brings
        // neither a skeletal mesh nor a colour set of its own: it reuses the parent's look (VR,
        // race and Life Labyrinth copies, Rubble Golem, Iceworm Queen). Its own colour set
        // makes a creature (Chalk/Ice/Lava Golem, Yeti, Lunar Salmon); materials alone do not
        // (VR copies import materials too).
        var looks = new Dictionary<string, (HashSet<string> Meshes, HashSet<string> ColorSets)>(StringComparer.OrdinalIgnoreCase);
        (HashSet<string> Meshes, HashSet<string> ColorSets) LookOf(string bpPath)
        {
            if (looks.TryGetValue(bpPath, out var known)) return known;
            var imports = LoadHeader(provider, bpPath) is { } pkg ? Imports(pkg) : [];
            var look = (imports.Where(i => i.Classes.Contains("SkeletalMesh")).Select(i => i.Path).ToHashSet(StringComparer.OrdinalIgnoreCase),
                        imports.Where(i => Stem(i.Path).Contains("DinoColorSet", StringComparison.OrdinalIgnoreCase)).Select(i => i.Path).ToHashSet(StringComparer.OrdinalIgnoreCase));
            return looks[bpPath] = look;
        }
        bool IsVariantOf(string child, string parent)
        {
            if (!registry.Creatures.ContainsKey(parent) || label[parent] != null || LookOf(parent).Meshes.Count == 0) return false;
            var (cm, cc) = LookOf(child);
            var (pm, pc) = LookOf(parent);
            return !cm.Except(pm, StringComparer.OrdinalIgnoreCase).Any() && !cc.Except(pc, StringComparer.OrdinalIgnoreCase).Any();
        }
        // A template borrows its look from a subclass: its mesh lives in a descendant's folder,
        // not its own (Draco_Character_BP in Dragons/Base uses Eclipsar/Umbra/Umbra). A parent
        // whose mesh is in its own folder is a creature even when a subclass shares that mesh
        // (Bigfoot, Yeti).
        var children = registry.Creatures.Values.Where(c => c.Parent != null)
            .ToLookup(c => c.Parent!, c => c.Path, StringComparer.OrdinalIgnoreCase);
        IEnumerable<string> Descendants(string bpPath) =>
            children[bpPath].SelectMany(c => Descendants(c).Prepend(c));
        string? TemplateFor(string bpPath)
        {
            var own = LookOf(bpPath).Meshes;
            if (own.Count == 0 || own.Any(m => m.StartsWith(Dir(bpPath) + "/", StringComparison.OrdinalIgnoreCase))) return null;
            return Descendants(bpPath).FirstOrDefault(d => own.All(m => m.StartsWith(Dir(d) + "/", StringComparison.OrdinalIgnoreCase)));
        }
        var result = new List<Creature>();
        foreach (var bp in registry.Creatures.Values)
        {
            var name = CreatureName(bp.Path);
            var variant = label[bp.Path];
            if (variant == null && TemplateFor(bp.Path) is { } owner)
                variant = $"abstract parent BP (template; its mesh lives in {CreatureName(owner)}'s folder)";
            // by folder role, not by name: test content, and structure / skill actors that use
            // the dino class (RemoteCamera, HelperWisp, ship-skill fish)
            if (variant == null && Regex.IsMatch(bp.Path, @"/Test[^/]*/", RegexOptions.IgnoreCase))
                variant = "test content";
            if (variant == null && Regex.IsMatch(bp.Path, @"/(Structures|Skills)/", RegexOptions.IgnoreCase))
                variant = "not a creature (structure/skill actor)";
            // a mission copy of a creature (Gauntlet2 STA, outposts); a mission-only creature
            // extending a generic template in CoreBlueprints (LostQueen) stays a creature (bosses once)
            if (variant == null && bp.Path.Contains("/Missions/", StringComparison.OrdinalIgnoreCase) &&
                bp.Parent != null && registry.Creatures.ContainsKey(bp.Parent) &&
                !bp.Parent.Contains("/CoreBlueprints/", StringComparison.OrdinalIgnoreCase))
                variant = $"mission copy of {CreatureName(bp.Parent)}";
            if (variant == null && bp.Parent != null && IsVariantOf(bp.Path, bp.Parent))
                variant = $"subclass of {Stem(bp.Parent)}";
            var rel = bp.Path[ContentRoot.Length..];
            var area = rel.Contains('/') ? rel[..rel.IndexOf('/')] : ""; // Mek_Character_Base_BP sits at the content root
            var dir = rel.Contains('/') ? Dir(rel) : "";
            var folder = Regex.Replace(dir.Length > area.Length ? dir[(area.Length + 1)..] : "", @"^Dinos/", "", RegexOptions.IgnoreCase);
            var buildArg = bp.Path;
            try { if (ResolveCharacterBp(provider, name).Equals(bp.Path, StringComparison.OrdinalIgnoreCase)) buildArg = name; }
            catch (Exception e) when (e is FileNotFoundException or InvalidDataException) { }
            result.Add(new Creature(name, buildArg, area, folder, bp.Path, variant, bp.Parent));
        }
        return result.OrderBy(c => c.Area, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// A creature name ("Raptor", "Wyvern_Fire", "Eclipsar") or a BP package path to the BP's
    /// path. Names resolve against the registry's creature blueprints (any folder); several
    /// matches prefer the base game (PrimalEarth) over DLC copies, mods never win, and anything
    /// still ambiguous is an error listing the paths.
    /// </summary>
    private static string ResolveCharacterBp(DefaultFileProvider provider, string input)
    {
        if (input.Contains('/'))
        {
            var path = FromGamePath(input.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase) ? input[..^7] : input);
            if (!provider.Files.ContainsKey($"{path}.uasset")) throw new FileNotFoundException($"no package {path}");
            return path;
        }
        var hits = Registry.Load(provider).Creatures.Keys
            .Where(p => CreatureName(p).Equals(input, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (hits.Count == 0) throw new FileNotFoundException($"no creature named '{input}' in the asset registry; pass the BP path explicitly");
        if (hits.Count == 1) return hits[0];
        var notMods = hits.Where(h => !h.StartsWith($"{ContentRoot}Mods/", StringComparison.OrdinalIgnoreCase)).ToList();
        if (notMods.Count == 1) return notMods[0];
        var baseGame = notMods.Where(h => h.StartsWith($"{ContentRoot}PrimalEarth/", StringComparison.OrdinalIgnoreCase)).ToList();
        if (baseGame.Count == 1) return baseGame[0];
        throw new InvalidDataException($"ambiguous dino '{input}', pass one path explicitly:\n  {string.Join("\n  ", hits)}");
    }

    private static MaterialInfo DescribeMaterial(DefaultFileProvider provider, string path, List<string> warnings, int depth = 0)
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

        var scalars = ReadScalarParameters(provider, path, pkg);
        var vectors = ReadRegionColors(provider, path, pkg);
        foreach (var kv in ReadVectorParameters(provider, path, pkg)) vectors.TryAdd(kv.Key, kv.Value);

        // An instance can be the parent of another (MoleRat_Colorize_Whiskers_MIC ->
        // MoleRat_Colorize_MIC -> MI_ASA_ABLantern_Dino): the child overrides some
        // parameters and inherits the rest. Merge the parent's description in, child first,
        // and report the material at the end of the chain as the master.
        var masterInfo = master != null ? imports.First(i => i.Path == master) : default;
        if (master != null && depth < 4 && masterInfo.Classes.Any(c => c.StartsWith("MaterialInstance")))
        {
            var parent = DescribeMaterial(provider, master, warnings, depth + 1);
            var own = textures.Where(t => t.Parameter != null).Select(t => t.Parameter!).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var inherited = parent.Textures.Where(t => t.Parameter != null && !own.Contains(t.Parameter)).ToList();
            textures = textures.Concat(inherited).ToList();
            foreach (var kv in parent.Scalars) scalars.TryAdd(kv.Key, kv.Value);
            foreach (var kv in parent.Vectors) vectors.TryAdd(kv.Key, kv.Value);
            if (inherited.Count > 0)
                warnings.Add($"material {Stem(path)}: inherits {inherited.Count} texture parameters from parent instance {Stem(master)}");
            master = parent.Master ?? master;
        }

        var tag = $"{Stem(path)} {(master != null ? Stem(master) : "")}";
        var blend = Regex.IsMatch(tag, "eye", RegexOptions.IgnoreCase) ? "eye"
                  : Regex.IsMatch(tag, "feather|fur|hair", RegexOptions.IgnoreCase) && textures.Any(t => t.Role == "opacity") ? "masked"
                  : "opaque";
        return new MaterialInfo(Stem(path), path, master, blend, textures, scalars, vectors);
    }

    /// <summary>
    /// Offsets of global parameter records {FName, Association 2, Index -1} in a material
    /// instance's bytes, without the master's parameter-name table that follows the real
    /// overrides: its entries repeat every 15 bytes, so the "value" after one is the next
    /// entry's bytes (IceFox_Feather_MIC "Brightness Factor" 6.6e-39, an integer read as a
    /// float). A record with another 15 bytes before or after it is a table entry.
    /// </summary>
    private static List<(int Offset, string Name)> ParameterRecords(byte[] data, string[] names)
    {
        var hits = new List<(int Offset, string Name)>();
        for (var o = 0; o + 17 <= data.Length; o++)
        {
            if (data[o + 8] != 2 || BitConverter.ToInt32(data, o + 9) != -1 || BitConverter.ToInt32(data, o + 4) != 0) continue;
            var ni = BitConverter.ToInt32(data, o);
            if (ni >= 0 && ni < names.Length) hits.Add((o, names[ni]));
        }
        var at = hits.Select(h => h.Offset).ToHashSet();
        return hits.Where(h => !at.Contains(h.Offset - 15) && !at.Contains(h.Offset + 15)).ToList();
    }

    // bytes that are not a float value (an integer, a misaligned match) read as tiny
    // magnitudes (6.6e-39, 5.2e-23, 1.8e-9); no material parameter is set that small
    private static bool PlausibleFloat(float v) => float.IsFinite(v) && Math.Abs(v) <= 1e6 && (v == 0 || Math.Abs(v) >= 1e-6);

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
        foreach (var (o, name) in ParameterRecords(data, names))
        {
            var v = BitConverter.ToSingle(data, o + 13);
            if (PlausibleFloat(v)) result.TryAdd(name, v);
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
        foreach (var (o, name) in ParameterRecords(data, names))
        {
            if (o + 29 > data.Length || !Regex.IsMatch(name, @"^Color[0-5]$")) continue;
            var c = Enumerable.Range(0, 4).Select(k => BitConverter.ToSingle(data, o + 13 + 4 * k)).ToArray();
            if (c.Any(x => !PlausibleFloat(x) || x < 0 || x > 50)) continue;
            result.TryAdd(name, c);
        }
        return result;
    }

    /// <summary>
    /// Every vector parameter override (FLinearColor or a packed 2D/4D value): records of the
    /// VectorParameterValues array are 49 bytes apart (scalars 37), so a record with a neighbour
    /// 49 bytes before or after it is a vector and its value is four floats (eyes: Pupil
    /// Texcoord (0.712, 0.299), the iris point on Turkey's body texture; DinoScleraColorInner).
    /// The scalar reader returns only a vector's first component.
    /// </summary>
    public static Dictionary<string, float[]> ReadVectorParameters(DefaultFileProvider provider, string path, IoPackage pkg)
    {
        var result = new Dictionary<string, float[]>();
        var names = pkg.NameMap.Select(n => n.Name).ToArray();
        var data = provider.Files[$"{path}.uasset"].Read();
        var records = ParameterRecords(data, names);
        var at = records.Select(r => r.Offset).ToHashSet();
        foreach (var (o, name) in records)
        {
            // the next vector 49 bytes on, or after the last one the next array (its int32
            // count, then a record: 53 on; Deinosuchus' only vector, Pupil Texcoord)
            if (o + 29 > data.Length || !(at.Contains(o + 49) || at.Contains(o + 53) || at.Contains(o - 49))) continue;
            var v = Enumerable.Range(0, 4).Select(k => BitConverter.ToSingle(data, o + 13 + 4 * k)).ToArray();
            if (v.All(PlausibleFloat)) result.TryAdd(name, v);
        }
        return result;
    }

    /// <summary>Texture role from the master material's parameter name.</summary>
    public static string ParameterRole(string parameter) => parameter.Trim() switch
    {
        // ASA masters (MI_ASA_*) and the older fur/feather masters (MM_GEN_DinoFur_*,
        // MM_DinoFur_Colorized_MIC, MIC_DinoFur_SplineThicken: DiffuseMap, NormalMap,
        // OpacityMask, ProjectedMask, ProjectedDarken)
        "Albedo Map" or "Fur Diffuse" or "Base Color" or "BaseColor" or "Diffuse" or "DiffuseMap" => "base",
        "ColorizationMask" or "_M ProjectedMask" or "ProjectedMask" => "regionMask",
        "Normal Map" or "Fur Normal" or "Normal" or "NormalMap" => "normal",
        "Fur Opacity" or "Opacity" or "Opacity Mask" or "OpacityMask" => "opacity",
        "Material Map" or "_L ProjectedMask" or "Fur PDO" => "packed",
        "_BC ProjectedDarken" or "ProjectedDarken" => "projectedBase",
        "Emissive Map" or "EmissiveMap" or "Extra Emissive Map" => "emissive",
        "DetailNormal Map" => "detail",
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
