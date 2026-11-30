using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using CUE4Parse.ACL;
using CUE4Parse.Compression;
using CUE4Parse.FileProvider;
using CUE4Parse.MappingsProvider.Usmap;
using CUE4Parse.UE4.Assets;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse.UE4.Assets.Exports.Animation.ACL;
using CUE4Parse.UE4.Assets.Exports.Material;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Objects.Core.Math;
using CUE4Parse.UE4.Readers;
using CUE4Parse.UE4.Versions;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Animations;
using CUE4Parse_Conversion.Dto;
using CUE4Parse_Conversion.Options;
using CUE4Parse_Conversion.Writers.ActorX.Structs.Animations;
using Serilog;

namespace ArkExtractor;

public static class Program
{
    private const string DefaultGameDir =
        "~/.local/share/Steam/steamapps/common/ARK Survival Ascended";

    private static string ExpandHome(string path) =>
        path.StartsWith("~/", StringComparison.Ordinal)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[2..])
            : path;

    private const float UnitScale = 0.01f; // UE centimeters -> glTF meters, matches CUE4Parse's glTF writer

    private static string _outRoot = "output";

    public static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Warning()
            .WriteTo.Console()
            .CreateLogger();

        if (args.Length < 1)
        {
            Usage();
            return 2;
        }

        var verb = args[0].ToLowerInvariant();
        if (verb == "search")
        {
            if (args.Length < 2) { Usage(); return 2; }
            return await RunSearch(args[1], args.Length > 2 ? int.Parse(args[2]) : 50);
        }

        if (verb == "list")
            return RunList(args.Skip(1).ToArray());

        if (args.Length < 2) { Usage(); return 2; }
        if (verb == "imports")
        {
            using var provider = BuildProvider();
            foreach (var path in args.Skip(1)) Discovery.DumpPackage(provider, path);
            return 0;
        }
        if (verb == "raw")
        {
            // debug: <package path> <out prefix> -> <out>.bin (uasset bytes) + <out>.names.json (name map)
            using var provider = BuildProvider();
            var pkg = (IoPackage)provider.LoadPackage($"{args[1]}.uasset");
            File.WriteAllBytes(args[2] + ".bin", provider.Files[$"{args[1]}.uasset"].Read());
            File.WriteAllText(args[2] + ".names.json", JsonSerializer.Serialize(pkg.NameMap.Select(n => n.Name).ToArray()));
            return 0;
        }
        if (verb == "registry")
        {
            // debug: asset registry entries whose package path contains the needle
            using var provider = BuildProvider();
            var reg = new CUE4Parse.UE4.AssetRegistry.FAssetRegistryState(provider.CreateReader("ShooterGame/AssetRegistry.bin"));
            foreach (var a in reg.PreallocatedAssetDataBuffers.Where(a => a.PackageName.Text.Contains(args[1], StringComparison.OrdinalIgnoreCase)).Take(12))
            {
                Console.WriteLine($"{a.PackageName.Text} [{a.AssetClass.Text}]");
                foreach (var kv in a.TagsAndValues.Where(kv => args.Length > 2 || kv.Key.Text.Contains("Class") || kv.Key.Text.Contains("Parent")))
                    Console.WriteLine($"   {kv.Key.Text} = {kv.Value}");
            }
            Console.WriteLine($"{reg.PreallocatedAssetDataBuffers.Length} assets in the registry");
            var dinos = reg.PreallocatedAssetDataBuffers
                .Where(a => a.AssetClass.Text == "Blueprint" && a.TagsAndValues.Any(kv => kv.Key.Text == "NativeParentClass" && kv.Value.EndsWith(".PrimalDinoCharacter'")))
                .Select(a => a.PackageName.Text).Distinct().ToList();
            File.WriteAllLines(Path.Combine(Path.GetTempPath(), "registry_dinos.txt"), dinos);
            Console.WriteLine($"{dinos.Count} blueprints with native parent PrimalDinoCharacter");
            return 0;
        }
        if (verb == "meshmats")
        {
            // debug: a skeletal mesh's material slots as CUE4Parse resolves them
            using var provider = BuildProvider();
            var m = provider.LoadPackageObject<USkeletalMesh>(args[1]);
            for (var i = 0; i < m.SkeletalMaterials.Length; i++)
            {
                var sm = m.SkeletalMaterials[i];
                Console.WriteLine($"slot {i}: slot '{sm.MaterialSlotName?.Text}' imported '{sm.ImportedMaterialSlotName?.Text}' material {sm.MaterialInterface?.Name ?? "null"} (index {sm.MaterialInterface?.Index})");
            }
            Console.WriteLine($"Materials: {string.Join(", ", m.Materials.Select(x => x?.Name ?? "null"))}");
            return 0;
        }
        if (verb == "discover")
        {
            using var provider = BuildProvider();
            var manifest = Discovery.Discover(provider, args[1]);
            Console.WriteLine(JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            return 0;
        }
        _outRoot = Environment.GetEnvironmentVariable("ARK_OUT_DIR") ?? _outRoot;

        try
        {
            var plan = ResolvePlan(args[1]);
            return verb switch
            {
                "extract" or "dino" => await RunDino(plan),
                "mesh" => await RunMesh(plan, texturesAndMaterials: false),
                "textures" => await RunTexturesOnly(plan),
                "anims" => await RunAnims(plan),
                _ => Usage(),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.GetType().Name}: {ex.Message}");
            for (var e = ex.InnerException; e != null; e = e.InnerException)
                Console.Error.WriteLine($"  inner {e.GetType().Name}: {e.Message.Split('\n')[0]}");
            Console.Error.WriteLine(string.Join('\n', (ex.StackTrace ?? "").Split('\n').Take(12)));
            return 1;
        }
    }

    private static int Usage()
    {
        Console.Error.WriteLine("""
            usage: ArkExtractor <verb> [args]
              discover  <dino>            print the discovered asset manifest (no files written)
              extract   <dino>            full extraction: manifest + mesh + textures + materials + animations
              mesh      <dino>            skeletal mesh -> glb
              textures  <dino>            mesh + every texture/material the mesh's materials import
              anims     <dino>            animation clips -> per-clip glb (requires mesh step first)
              <dino> is a name ("Dodo"), a Character BP / package path, or a legacy profile .json
              search    <substring> [n]   list matching package paths
              list      [--all] [--details] [--json <file>]
                                          every creature: build argument, content area, variant guess;
                                          --details runs discovery per creature (mesh, colour set, clips)
            env: ARK_GAME_DIR, ARK_OUT_DIR, ARK_USMAP
            """);
        return 2;
    }

    // ---------------------------------------------------------------- provider

    private static DefaultFileProvider BuildProvider()
    {
        var gameDir = Environment.GetEnvironmentVariable("ARK_GAME_DIR")
                      ?? ExpandHome(DefaultGameDir);
        var paks = Path.Combine(gameDir, "ShooterGame", "Content", "Paks");
        if (!Directory.Exists(paks))
            throw new DirectoryNotFoundException($"Pak directory not found: {paks} (set ARK_GAME_DIR to the install, or run scripts/build_dino.sh which detects it)");

        // ASA containers are unencrypted; compression is Oodle + LZ4.
        // OodleHelper auto-provisions liboodle-data-shared.so on first use.
        try
        {
            OodleHelper.Initialize();
            Console.WriteLine($"Oodle ready: {(OodleHelper.Instance is not null ? "yes" : "no (LZ4-only)")}");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"WARNING: Oodle init failed ({ex.Message}); Oodle-compressed blocks will fail.");
        }

        // Current ASA builds cook with a UE5.6-era zen header. The packages carry no
        // versioning info, and the container default for this game (UE5 ver 1013) is
        // below VERSE_CELLS (1015), which makes the parser skip FZenPackageCellOffsets
        // and desync the whole header. Pin the file version explicitly instead.
        var provider = new DefaultFileProvider(
            paks,
            SearchOption.AllDirectories,
            new VersionContainer(EGame.GAME_ARKSurvivalAscended, ver: new FPackageFileVersion(522, 1015)),
            StringComparer.OrdinalIgnoreCase);

        // Unversioned properties require type mappings (.usmap). Search the usual spots.
        var usmap = new[]
            {
                Environment.GetEnvironmentVariable("ARK_USMAP"),
                Path.Combine(AppContext.BaseDirectory, "Mappings.usmap"),
                "Mappings.usmap",
                "config/Mappings.usmap",
                "../../config/Mappings.usmap",
            }
            .Where(p => !string.IsNullOrEmpty(p) && File.Exists(p))
            .FirstOrDefault();
        if (usmap is not null)
        {
            provider.MappingsContainer = new FileUsmapTypeMappingsProvider(usmap);
            Console.WriteLine($"Mappings: {usmap}");
        }
        else
        {
            Console.Error.WriteLine("WARNING: no Mappings.usmap found (ARK_USMAP, config/, cwd). " +
                                    "Unversioned assets (meshes, anims) will fail to load.");
        }

        Console.WriteLine($"Mounting {paks} ...");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        provider.Initialize();
        var vfs = provider.Mount();
        Console.WriteLine($"Mounted {vfs} archives, {provider.Files.Count} files in {sw.Elapsed.TotalSeconds:F1}s");
        return provider;
    }

    // ---------------------------------------------------------------- list

    private static int RunList(string[] opts)
    {
        var all = opts.Contains("--all");
        var details = opts.Contains("--details");
        var ji = Array.IndexOf(opts, "--json");
        var jsonPath = ji >= 0 && ji + 1 < opts.Length ? opts[ji + 1] : null;

        using var provider = BuildProvider();
        var creatures = Discovery.ListCreatures(provider);
        var shown = all ? creatures : creatures.Where(c => c.Variant == null).ToList();
        var rows = shown.Select(c => new Dictionary<string, object?>
        {
            ["name"] = c.Name, ["build"] = c.BuildArg, ["area"] = c.Area, ["folder"] = c.Folder,
            ["path"] = c.Path, ["variant"] = c.Variant, ["parent"] = c.Parent,
        }).ToList();
        if (details)
        {
            // discovery per creature is independent and loads meshes: run it on every core,
            // each worker thread with its own provider (no shared reader state)
            var n = 0;
            var providers = new System.Collections.Concurrent.ConcurrentBag<DefaultFileProvider>();
            using var local = new ThreadLocal<DefaultFileProvider>(() => { var p = BuildProvider(); providers.Add(p); return p; });
            Parallel.For(0, shown.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            {
                var row = rows[i];
                var sw = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    var m = Discovery.Discover(local.Value!, shown[i].Path);
                    if (Environment.GetEnvironmentVariable("ARK_TIMING") != null)
                        Console.Error.WriteLine($"\nTIMING {sw.Elapsed.TotalSeconds:0.0}s {shown[i].Name}");
                    row["mesh"] = Discovery.Stem(m.Mesh);
                    row["otherMeshes"] = m.OtherMeshes.Count;
                    row["colorSet"] = m.ColorSet != null;
                    row["meshPath"] = m.Mesh;
                    row["colorSetPath"] = m.ColorSet;
                    row["meshFrom"] = m.MeshFrom;
                    row["materialPaths"] = string.Join("|", m.Materials.Select(x => x.Path).OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
                    row["materials"] = m.Materials.Count;
                    row["clips"] = m.Animations.Count;
                    row["notes"] = m.Warnings.Count > 0 ? string.Join("; ", m.Warnings) : null;
                }
                catch (Exception e)
                {
                    row["error"] = $"{e.GetType().Name}: {e.Message.Split('\n')[0]}";
                }
                var k = Interlocked.Increment(ref n);
                Console.Error.Write($"\r  discovered {k}/{shown.Count}   ");
            });
            foreach (var p in providers) p.Dispose();
        }
        if (details) Console.Error.WriteLine();
        // A BP with no mesh anywhere in its chain that other creature BPs extend is an abstract
        // base (Axolotl_Character_BP -> Axolotl_Large / Axolotl_Small), not a broken creature.
        if (details)
        {
            var noMesh = rows.Where(r => r.TryGetValue("error", out var e) && ((string)e!).Contains("imports no skeletal mesh")).ToList();
            if (noMesh.Count > 0)
            {
                var extendedBy = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                foreach (var c in creatures)
                    foreach (var imp in Discovery.ImportedPaths(provider, c.Path))
                        (extendedBy.TryGetValue(imp, out var l) ? l : extendedBy[imp] = []).Add(c.Name);
                foreach (var r in noMesh)
                    if (extendedBy.TryGetValue((string)r["path"]!, out var kids) && kids.Count > 0)
                    {
                        r["variant"] = $"abstract parent BP (no mesh; extended by {string.Join(", ", kids.Distinct().Take(4))})";
                        r.Remove("error");
                    }
            }
        }

        // A BP whose mesh carries no material and which names no colour set, while
        // subclasses extend it, is a base for them (ShoulderDragon_Character_BP: bare mesh;
        // _Autumn/_Spring/_Summer/_Winter each import their own mesh and colour set). The
        // subclasses are the creatures: listed and built instead of the base.
        if (details)
        {
            foreach (var r in rows.ToList())
            {
                if (r.ContainsKey("error") || !r.ContainsKey("mesh") || !Equals(r["materials"], 0) || !Equals(r["colorSet"], false)) continue;
                // the registry's children of this BP (some may already be listed as creatures:
                // the seasons bring their own mesh and colour set)
                var subs = creatures.Where(c => string.Equals(c.Parent, (string)r["path"]!, StringComparison.OrdinalIgnoreCase)).ToList();
                if (subs.Count == 0) continue;
                r["variant"] = $"abstract parent BP (no materials or colour set; built as {string.Join(", ", subs.Select(x => x.Name))})";
                foreach (var c in subs.Where(c => !rows.Any(x => string.Equals((string)x["path"]!, c.Path, StringComparison.OrdinalIgnoreCase))))
                {
                    var row = new Dictionary<string, object?>
                    {
                        ["name"] = c.Name, ["build"] = c.BuildArg, ["area"] = c.Area, ["folder"] = c.Folder,
                        ["path"] = c.Path, ["variant"] = null, ["parent"] = c.Parent,
                    };
                    try
                    {
                        var m = Discovery.Discover(provider, c.Path);
                        row["mesh"] = Discovery.Stem(m.Mesh);
                        row["otherMeshes"] = m.OtherMeshes.Count;
                        row["colorSet"] = m.ColorSet != null;
                    row["meshPath"] = m.Mesh;
                    row["colorSetPath"] = m.ColorSet;
                    row["meshFrom"] = m.MeshFrom;
                    row["materialPaths"] = string.Join("|", m.Materials.Select(x => x.Path).OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
                        row["materials"] = m.Materials.Count;
                        row["clips"] = m.Animations.Count;
                        row["notes"] = m.Warnings.Count > 0 ? string.Join("; ", m.Warnings) : null;
                    }
                    catch (Exception e) { row["error"] = $"{e.GetType().Name}: {e.Message.Split('\n')[0]}"; }
                    rows.Add(row);
                }
            }
        }

        // A copy of its parent: discovery resolved the same mesh, colour set and materials as
        // the parent creature (own materials make a look: Wyvern_Ash vs Wyvern_Fire). "Parent" is
        // the registry parent or the BP discovery took the mesh from (EndBoss_Character's class
        // parent is the generic root; its mesh comes from EndBossDragon) (a subclass importing only gear: EndBoss_Character -> EndBossDragon,
        // ScrapGolem_ClubARK -> RockGolem with a hat). Decided here, where the chosen mesh is known.
        if (details)
        {
            var byPath = rows.Where(r => r["variant"] == null && !r.ContainsKey("error") && r.ContainsKey("meshPath"))
                .ToDictionary(r => (string)r["path"]!, StringComparer.OrdinalIgnoreCase);
            foreach (var r in byPath.Values.ToList())
                foreach (var parent in new[] { r["parent"] as string, r["meshFrom"] as string }.Where(x => x != null).Distinct(StringComparer.OrdinalIgnoreCase))
                if (r["variant"] == null && byPath.TryGetValue(parent!, out var pr) && pr != r &&
                    string.Equals((string?)r["meshPath"], (string?)pr["meshPath"], StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((string?)r["colorSetPath"], (string?)pr["colorSetPath"], StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((string?)r["materialPaths"], (string?)pr["materialPaths"], StringComparison.OrdinalIgnoreCase))
                    r["variant"] = $"copy of {pr["name"]} (same mesh, colour set and materials)";
        }

        foreach (var area in rows.GroupBy(r => (string)r["area"]!))
        {
            Console.WriteLine($"\n== {area.Key} ({area.Count()})");
            foreach (var r in area)
            {
                var line = $"  {r["build"],-28}";
                if (!ReferenceEquals(r["build"], r["name"]) && ((string)r["build"]!).Contains('/')) line = $"  {r["name"],-28}";
                if (r["variant"] != null) line += $" [{r["variant"]}]";
                if (details && r.ContainsKey("mesh") | r.ContainsKey("error"))
                    line += r.ContainsKey("error")
                        ? $"  ERROR {r["error"]}"
                        : $"  mesh {r["mesh"]}, {(true.Equals(r["colorSet"]) ? "colours" : "NO colour set")}, {r["materials"]} materials, {r["clips"]} clips" +
                          (r["notes"] != null ? "  (" + r["notes"] + ")" : "");
                if (((string)r["build"]!).Contains('/')) line += $"\n      build with: {r["build"]}";
                Console.WriteLine(line);
            }
        }
        var hidden = creatures.Count - shown.Count;
        Console.WriteLine($"\n{shown.Count} creatures" + (hidden > 0 ? $" ({hidden} likely variants hidden; --all shows them)" : "") +
                          (details ? $", {rows.Count(r => r.ContainsKey("error"))} discovery errors" : ""));
        if (jsonPath != null)
        {
            File.WriteAllText(jsonPath, JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"-> {jsonPath}");
        }
        return 0;
    }

    // ---------------------------------------------------------------- search

    private static async Task<int> RunSearch(string needle, int limit)
    {
        using var provider = BuildProvider();
        var matches = provider.Files.Keys
            .Where(k => k.Contains(needle, StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k, StringComparer.Ordinal)
            .Take(limit * 10)
            .ToList();
        foreach (var m in matches.Take(limit))
            Console.WriteLine(m);
        Console.WriteLine($"{Math.Min(matches.Count, limit)} shown of {matches.Count}{(matches.Count >= limit * 10 ? "+" : "")} matches");
        await Task.CompletedTask;
        return 0;
    }

    // ---------------------------------------------------------------- options

    private static ExportOptions GltfOptions => new(
        meshFormat: EMeshFormat.Gltf2,
        textureFormat: ETextureFormat.Png,
        materialDepth: EMaterialDepth.TopLayerOnly,
        socketFormat: ESocketFormat.Bone,
        exportMaterials: true);

    private static string NameDir(ExtractPlan p) => Path.Combine(_outRoot, p.Name);

    /// <summary>
    /// A dino name or package path goes through discovery (and writes the
    /// manifest with provenance); a .json argument is a legacy hand-written profile.
    /// </summary>
    private static ExtractPlan ResolvePlan(string arg)
    {
        using var provider = BuildProvider();
        if (arg.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return ProfileToPlan(provider, DinoProfile.Load(arg));

        var manifest = Discovery.Discover(provider, arg);
        foreach (var w in manifest.Warnings) Console.WriteLine($"  discover: {w}");
        var plan = Discovery.ToPlan(manifest);
        Console.WriteLine($"discovered {manifest.Name}: mesh {Discovery.Stem(plan.MeshPath)}, skeleton {Discovery.Stem(plan.SkeletonPath)}, " +
                          $"{plan.MaterialPaths.Count} materials, {plan.TexturePaths.Count} textures, {plan.AnimationPaths.Count} clips");

        var colors = Colors.Read(provider, manifest.ColorSet, Path.Combine(NameDir(plan), "source"), manifest.Materials);
        foreach (var w in colors.Warnings) Console.WriteLine($"  colors: {w}");
        WriteJson(Path.Combine(NameDir(plan), "json", $"{plan.Name}_colors.json"), colors);
        Console.WriteLine($"colors: {colors.Regions.Count} regions ({string.Join(", ", colors.Regions.Select(r => $"{r.Index} {r.Name}"))}), " +
                          $"unused [{string.Join(",", colors.UnusedRegions)}], table {colors.Table.Count} colours");

        var gameDir = Environment.GetEnvironmentVariable("ARK_GAME_DIR")
                      ?? ExpandHome(DefaultGameDir);
        var sources = new[] { manifest.CharacterBp, plan.MeshPath, plan.SkeletonPath }
            .Concat(manifest.ColorSet is { } cs ? [cs] : [])
            .Concat(plan.MaterialPaths).Concat(plan.TexturePaths).Concat(plan.AnimationPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x, x => Discovery.Sha256(provider, x));
        WriteJson(Path.Combine(NameDir(plan), "json", $"{plan.Name}_manifest.json"), new
        {
            manifest,
            provenance = new
            {
                extractedUtc = DateTime.UtcNow.ToString("O"),
                gameDir,
                steamBuildId = Discovery.SteamBuildId(gameDir),
                packageSha256 = sources,
            },
        });
        return plan;
    }

    /// <summary>Legacy profile: root-relative dirs + include globs, resolved to explicit paths.</summary>
    private static ExtractPlan ProfileToPlan(DefaultFileProvider provider, DinoProfile p)
    {
        IEnumerable<string> Paths(IEnumerable<DinoProfile.AssetSection> sections) => sections.SelectMany(sec =>
            ResolveAssetStems(provider, p, sec.Dir, sec.Include)
                .Select(stem => $"{p.Root}/{(string.IsNullOrEmpty(sec.Dir) ? "" : sec.Dir + "/")}{stem}"));
        var anims = p.Animations is { } a
            ? ResolveAssetStems(provider, p, a.Dir, a.Include)
                .Where(stem => !DinoProfile.Matches(stem, a.Exclude))
                .Select(stem => $"{p.Root}/{a.Dir}/{stem}").ToList()
            : [];
        return new ExtractPlan(p.Name, $"{p.Root}/{p.Mesh}", $"{p.Root}/{p.Skeleton}",
            Paths(p.Textures).ToList(), Paths(p.Materials).ToList(), anims);
    }

    // ---------------------------------------------------------------- mesh

    private static async Task<int> RunDino(ExtractPlan p)
    {
        var rc = await RunMesh(p, texturesAndMaterials: true);
        if (rc != 0) return rc;
        return await RunAnims(p);
    }

    private static async Task<int> RunMesh(ExtractPlan p, bool texturesAndMaterials)
    {
        using var provider = BuildProvider();
        var meshPath = p.MeshPath; // no extension: the loader parses a trailing ".x" as an export name

        USkeletalMesh mesh;
        try
        {
            mesh = provider.LoadPackageObject<USkeletalMesh>(meshPath);
        }
        catch (Exception ex)
        {
            for (var e = ex; e != null; e = e.InnerException)
                Console.Error.WriteLine($"LOAD ERR {e.GetType().Name}: {e.Message}");
            Console.Error.WriteLine(string.Join("\n", (ex.StackTrace ?? "").Split('\n').Take(6)));
            throw new InvalidDataException($"Could not load skeletal mesh {meshPath}");
        }

        var session = new ExportSession();
        session.Add(mesh);

        var textureNames = new List<string>();
        if (texturesAndMaterials)
        {
            foreach (var ap in p.TexturePaths)
            {
                if (provider.TryLoadPackageObject<UTexture2D>(ap, out var tex))
                {
                    session.Add(tex);
                    textureNames.Add(Discovery.Stem(ap));
                }
                else Console.Error.WriteLine($"  texture not found: {ap}");
            }

            foreach (var ap in p.MaterialPaths)
                if (provider.TryLoadPackageObject<UMaterialInterface>(ap, out var mat))
                    session.Add(mat);
                else Console.Error.WriteLine($"  material not loadable (kept in manifest only): {ap}");
        }

        // untouched exporter output (mesh glb, material JSON, texture PNGs): kept as evidence
        var rawDir = Path.Combine(NameDir(p), "source");
        Directory.CreateDirectory(rawDir);

        var progress = new Progress<ExportProgress>(pr =>
        {
            if (pr.LastResult is { } r && !r.Success)
                Console.Error.WriteLine($"  export failed: {r.ObjectPath}: {r.Error?.Message}");
            Console.Write($"\r  exporting {pr.DisplayText}    ");
        });

        var results = await session.RunAsync(rawDir, GltfOptions, progress);
        Console.WriteLine();

        var glb = results
            .FirstOrDefault(r => r.Success && r.DiskFilePaths?.Any(f => f.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) == true)
            .DiskFilePaths?.FirstOrDefault(f => f.EndsWith(".glb", StringComparison.OrdinalIgnoreCase));
        if (glb is null)
        {
            Console.Error.WriteLine("No glTF output produced. Raw results:");
            foreach (var r in results) Console.Error.WriteLine($"  {r.ObjectPath} -> {(r.Success ? string.Join(",", r.DiskFilePaths ?? []) : r.Error?.Message)}");
            return 1;
        }

        Directory.CreateDirectory(NameDir(p));
        var outGlb = Path.Combine(NameDir(p), $"{p.Name}.glb");
        File.Copy(glb, outGlb, overwrite: true);
        Console.WriteLine($"mesh -> {outGlb} ({new FileInfo(outGlb).Length / 1024 / 1024:F1} MB)");

        // skeleton JSON (raw UE-space rest transforms) straight off the mesh's recovered reference
        // skeleton - USkeleton assets fail to load for the same property-schema reason the mesh did.
        var refSkel = mesh.ReferenceSkeleton;
        WriteSkeletonJson(Path.Combine(NameDir(p), "json", $"{p.Name}_skeleton.json"), refSkel);
        Console.WriteLine($"skeleton -> json/{p.Name}_skeleton.json ({refSkel.FinalRefBoneInfo.Length} bones)");

        // collect exported PNGs into textures/
        var texOutDir = Path.Combine(NameDir(p), "textures");
        Directory.CreateDirectory(texOutDir);
        var pngCount = 0;
        foreach (var r in results.Where(r => r.Success && r.ObjectPath.Contains("/Texture/", StringComparison.OrdinalIgnoreCase) || textureNames.Any(t => r.ObjectPath.EndsWith($".{t}", StringComparison.OrdinalIgnoreCase))))
        {
            foreach (var f in r.DiskFilePaths ?? [])
            {
                if (!f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                var dest = Path.Combine(texOutDir, Path.GetFileName(f));
                File.Copy(f, dest, overwrite: true); pngCount++;
            }
        }
        Console.WriteLine($"textures -> textures/*.png ({pngCount})");
        return 0;
    }

    private static async Task<int> RunTexturesOnly(ExtractPlan p)
    {
        var rc = await RunMesh(p, texturesAndMaterials: true);
        Console.WriteLine("(textures are exported as part of the mesh run; see output/<name>/textures/)");
        return rc;
    }

    // ---------------------------------------------------------------- animations

    private static async Task<int> RunAnims(ExtractPlan p)
    {
        using var provider = BuildProvider();

        var baseGlb = Path.Combine(NameDir(p), $"{p.Name}.glb");
        if (!File.Exists(baseGlb))
            throw new InvalidOperationException($"Run the mesh step first — {baseGlb} provides the bind matrices.");
        var baseSkin = GlbReader.ReadFirstSkin(baseGlb);
        Console.WriteLine($"base skin: {baseSkin.JointNames.Length} joints");

        if (!provider.TryLoadPackageObject<USkeletalMesh>(p.MeshPath, out var mesh))
            throw new InvalidDataException($"Mesh not found: {p.MeshPath} — run the mesh step first");
        var refSkel = mesh.ReferenceSkeleton;
        var meshPose = refSkel.FinalRefBonePose;
        var boneNames = refSkel.FinalRefBoneInfo.Select(i => i.Name.Text).ToArray();

        var armatureName = $"{Discovery.Stem(p.MeshPath)}.ao"; // mirrors CUE4Parse's glTF armature node naming

        var candidates = p.AnimationPaths.Select(a => (Key: a, Stem: Discovery.Stem(a))).ToList();
        Console.WriteLine($"{candidates.Count} animation candidates");

        var animDir = Path.Combine(NameDir(p), "anims");
        Directory.CreateDirectory(animDir);

        var report = new List<object>();
        var warnings = new List<string>();

        var loaded = new List<(string Stem, UAnimSequence Seq)>();
        foreach (var (key, stem) in candidates)
        {
            Console.Write($"\r  load {loaded.Count + 1}/{candidates.Count}  {stem,-40}");
            if (!provider.TryLoadPackageObject<UAnimSequence>(key, out var animSeq))
            {
                warnings.Add($"{stem}: not a UAnimSequence, skipped");
                continue;
            }
            if (animSeq.GetTrackMap().Length == 0)
            {
                warnings.Add($"{stem}: no bone tracks, skipped");
                continue;
            }
            loaded.Add((stem, animSeq));
        }

        // Track→bone mapping. Each clip's track map indexes the USkeleton's bone
        // tree, which is NOT the mesh's order (the skeleton has extra eye bones
        // and puts the eyelids last). The USkeleton export does not deserialize
        // (property-schema drift), so its FReferenceSkeleton is read from the raw
        // export bytes; that also gives the exact ref pose ACL fills stripped
        // (default) subtracks from.
        var skel = ReadSkeletonRef(provider, p.SkeletonPath);
        var meshIndex = boneNames.Select((n, i) => (n, i)).ToDictionary(x => x.n, x => x.i);
        var skelToMesh = skel.Names.Select(n => meshIndex.TryGetValue(n, out var m) ? m : -1).ToArray();
        var unmatched = boneNames.Where(n => !skel.Names.Contains(n)).ToList();
        if (unmatched.Count > 0) throw new InvalidDataException($"mesh bones missing from {Discovery.Stem(p.SkeletonPath)}: {string.Join(", ", unmatched)}");
        Console.WriteLine($"skeleton {Discovery.Stem(p.SkeletonPath)}: {skel.Names.Length} bones, {skelToMesh.Count(m => m >= 0)} on the mesh, {skelToMesh.Select((m, s) => m >= 0 && m != s).Count(x => x)} reordered");
        var poseDiff = skelToMesh.Select((m, s) => m >= 0 && !SamePose(skel.Pose[s], meshPose[m]) ? skel.Names[s] : null).Where(x => x != null).ToList();
        if (poseDiff.Count > 0) warnings.Add($"skeleton ref pose differs from mesh bind on: {string.Join(", ", poseDiff)}");

        // the GLB rest pose is the mesh's own bind pose — what the base file and
        // the inverse bind matrices are (and stay) built from
        var boneNodes = new AnimGlbWriter.BoneNode[boneNames.Length];
        for (var b = 0; b < boneNodes.Length; b++)
        {
            boneNodes[b] = new AnimGlbWriter.BoneNode(
                boneNames[b],
                refSkel.FinalRefBoneInfo[b].ParentIndex,
                ConvT(meshPose[b].Translation),
                ConvR(meshPose[b].Rotation),
                ConvS(meshPose[b].Scale3D));
        }

        // A bone deforms the mesh when a vertex is weighted to it or to a bone below it.
        // IK targets (foot_root_ik/*_ball_ik), sockets and unweighted tips deform nothing:
        // they move freely by design (an IK target follows the foot wherever it goes), so
        // the plausibility checks, which look for visible decode damage, skip them.
        var deforms = new bool[boneNodes.Length];
        for (var b = 0; b < boneNodes.Length; b++)
            if (baseSkin.WeightedJoints.Contains(boneNames[b]))
                for (var a = b; a >= 0 && !deforms[a]; a = boneNodes[a].ParentIndex) deforms[a] = true;
        if (baseSkin.WeightedJoints.Count == 0)
            throw new InvalidDataException($"{baseGlb}: no skin weights read; cannot tell deforming bones");
        var helperBones = boneNames.Where((_, b) => !deforms[b]).ToList();
        if (helperBones.Count > 0)
            Console.WriteLine($"non-deforming bones (excluded from plausibility checks): {string.Join(", ", helperBones)}");

        // decode each clip against the skeleton ref pose and write the GLBs
        int MeshBone(int skelIdx) => skelIdx >= 0 && skelIdx < skelToMesh.Length ? skelToMesh[skelIdx] : -1;

        // Translation retargeting (USkeleton BoneTree): how the engine maps a clip's bone
        // translations onto this mesh. Animation (0) uses the clip as is; every other mode
        // is handled explicitly, and an unknown one throws.
        var retargetMode = new byte[boneNames.Length];
        var skelPoseForMesh = (FTransform[])meshPose.Clone();
        for (var si = 0; si < skel.Names.Length; si++)
            if (skelToMesh[si] is var mi && mi >= 0)
            {
                skelPoseForMesh[mi] = skel.Pose[si];
                if (skel.RetargetModes != null) retargetMode[mi] = skel.RetargetModes[si];
            }
        if (skel.RetargetModes == null)
            warnings.Add("skeleton BoneTree retargeting modes unreadable; assuming Animation (clip translations as authored) for every bone");
        var modeCounts = retargetMode.GroupBy(m => m).ToDictionary(g => ((EBoneTranslationRetargetingMode)g.Key).ToString(), g => g.Count());
        Console.WriteLine($"translation retargeting: {string.Join(", ", modeCounts.Select(kv => $"{kv.Key} {kv.Value}"))}");

        void ApplyRetargeting(FTransform[]?[] locals)
        {
            for (var b = 0; b < locals.Length; b++)
            {
                if (locals[b] is not { } keys || retargetMode[b] == 0) continue;
                var mesh = meshPose[b].Translation;
                var src = skelPoseForMesh[b].Translation;
                for (var f = 0; f < keys.Length; f++)
                {
                    var t = keys[f].Translation;
                    keys[f].Translation = (EBoneTranslationRetargetingMode)retargetMode[b] switch
                    {
                        EBoneTranslationRetargetingMode.Skeleton => mesh,
                        EBoneTranslationRetargetingMode.AnimationScaled => src.Size() > 1e-4f ? t * (mesh.Size() / src.Size()) : t,
                        var m => throw new NotSupportedException($"translation retargeting mode {m} (bone {boneNames[b]}) is not implemented"),
                    };
                }
            }
        }

        // Additive clips are deltas authored against a base pose: a frame of another
        // sequence (ABPT_AnimFrame), that sequence time-scaled to the clip
        // (ABPT_AnimScaled), or the ref pose. Absolute clips decode first so their
        // poses are available as bases; each additive is then rebuilt as
        // base(t) (+) delta(t) on every bone, as the engine composes it.
        var absolutePoses = new Dictionary<string, FTransform[]?[]>(StringComparer.OrdinalIgnoreCase);
        var suspects = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var reviewNotes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var layers = new Dictionary<string, (FTransform[]?[] Locals, float[] Times)>(StringComparer.OrdinalIgnoreCase);
        var stats = new Dictionary<string, (double RootTravel, bool Seamless)>(StringComparer.OrdinalIgnoreCase);
        var clipLengths = new Dictionary<string, Dictionary<int, float>>(StringComparer.OrdinalIgnoreCase);
        var storedAbsoluteClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void FinishClip(string stem, UAnimSequence seq, AnimGlbWriter.ClipData clip, FTransform[]?[] locals, float[] times)
        {
            if (seq.AdditiveAnimType == EAdditiveAnimationType.AAT_None)
            {
                ApplyRetargeting(locals);
                absolutePoses[stem] = locals;
            }
            FTransform[]?[]? layer = null;
            if (Environment.GetEnvironmentVariable("ARK_DUMP_DELTA") is { } dumpClip && dumpClip.Equals(stem, StringComparison.OrdinalIgnoreCase))
                for (var b = 0; b < locals.Length; b++)
                    if (locals[b] is { Length: > 0 } dk)
                        Console.Error.WriteLine($"DELTA {boneNames[b]} scale f0 {dk[0].Scale3D} fmid {dk[dk.Length / 2].Scale3D} trans f0 {dk[0].Translation}");
            var storedAbsolute = seq.AdditiveAnimType != EAdditiveAnimationType.AAT_None && StoredAbsolute(locals);
            if (storedAbsolute)
            {
                // flagged additive, but the data is a full local pose (no base was
                // subtracted: LanternBird-Torpid-Eat, FireLion_Roar have an empty base);
                // composing it onto the reference pose would add every offset twice
                warnings.Add($"{stem}: flagged additive but its tracks are absolute local poses (translations at the rest offsets, not near zero); used as an absolute clip");
                ApplyRetargeting(locals);
                absolutePoses[stem] = locals;
                storedAbsoluteClips.Add(stem);
            }
            else if (seq.AdditiveAnimType != EAdditiveAnimationType.AAT_None)
            {
                NormaliseAdditiveScale(stem, locals);
                layer = ComposeAdditive(stem, seq, locals, times.Length);
            }
            ApplyRootLock(stem, seq, locals);
            var suspect = PlausibilityProblem(locals, meshPose, boneNodes, boneNames, deforms, out var review);
            if (review != null) reviewNotes[stem] = review;
            if (suspect != null)
            {
                suspects[stem] = suspect;
                warnings.Add($"{stem}: SUSPECT {suspect}");
            }
            // RateScale is the game's playback speed for the sequence: bake it into the
            // key times so the clip plays as long in Blender as it does in game
            var rate = Math.Abs(seq.RateScale) > 1e-4f ? Math.Abs(seq.RateScale) : 1f;
            if (seq.RateScale < 0) warnings.Add($"{stem}: negative RateScale {seq.RateScale} (reverse playback) not applied");
            var playTimes = rate == 1f ? times : times.Select(t => t / rate).ToArray();
            EmitClipSamplers(clip, locals, playTimes, boneNodes);
            if (layer != null) layers[stem] = (layer, playTimes);
            stats[stem] = ClipStats(locals, boneNodes);
            // per-bone median length (relative to the mesh) for the cross-clip consensus check
            var med = new Dictionary<int, float>();
            for (var b = 0; b < locals.Length; b++)
            {
                if (locals[b] is not { Length: > 0 } keys || !deforms[b]) continue;
                var par = boneNodes[b].ParentIndex;
                if (par < 0 || boneNodes[par].ParentIndex < 0) continue;
                var restLen = meshPose[b].Translation.Size();
                if (restLen < 1f) continue;
                var r = keys.Select(k => k.Translation.Size() / restLen).OrderBy(x => x).ToArray();
                med[b] = r[r.Length / 2];
            }
            clipLengths[stem] = med;
        }
        loaded = loaded.OrderBy(x => x.Seq.AdditiveAnimType != EAdditiveAnimationType.AAT_None).ToList();

        // bForceRootLock: the engine replaces the root bone's whole transform while the
        // clip plays (UAnimSequence::ResetRootBoneForRootMotion), per RootMotionRootLock.
        // Rex death clips key the root at scale 2.43 that the game never shows because of it.
        // bEnableRootMotion moves the actor instead of the root bone, which looks the same
        // as an animated root, so the motion is kept and only recorded.
        void ApplyRootLock(string stem, UAnimSequence seq, FTransform[]?[] locals)
        {
            if (!seq.GetOrDefault<bool>("bForceRootLock") || locals.Length == 0 || locals[0] is not { Length: > 0 } root)
                return;
            var mode = seq.GetOrDefault<ERootMotionRootLock>("RootMotionRootLock");
            FTransform locked = mode switch
            {
                ERootMotionRootLock.RefPose => meshPose[0],
                ERootMotionRootLock.AnimFirstFrame => root[0],
                ERootMotionRootLock.Zero => FTransform.Identity,
                _ => throw new NotSupportedException($"RootMotionRootLock {mode} is not implemented"),
            };
            for (var f = 0; f < root.Length; f++) root[f] = locked;
        }

        // Rebuilds an additive clip as an absolute one, the way the engine composes it.
        // Every additive kind and base-pose type is handled explicitly; an unknown one
        // throws rather than being treated as some other kind (treating mesh-space
        // offsets as local-space ones is how the Aim/Call clips once came out crumpled).
        //   AAT_LocalSpaceBase:          local[b] = delta[b] (+) base[b]
        //   AAT_RotationOffsetMeshSpace: base rotations -> mesh space (rotation only),
        //                                ms'[b] = delta[b].R * ms[b], back to local;
        //                                translation and scale still accumulate locally
        //   (FAnimationRuntime::AccumulateLocalSpaceAdditivePose /
        //    AccumulateMeshSpaceRotationAdditiveToLocalPose)
        // Returns, for local-space additives, a "layer" form for Blender's NLA Combine
        // mode (null for mesh-space ones, which Blender cannot layer). Combine evaluates
        // basis = lower x upper in each bone's rest frame, while UE applies the delta
        // before the base in parent space; the layer is therefore expressed relative to
        // the authored base, Y = base^-1 * delta * base, keyed as local = rest * Y. It is
        // exact over the authored base pose and approximate over other bases.
        // Additive scale comes in two conventions. Most clips store a delta (0 = unchanged;
        // the engine applies Base * (1 + d)); some store the ratio (1 = unchanged) on every
        // bone: Plesiosaur-Attack-Bite (legacy), Wyvern-Fly-Attack_Fire (ACL), all 119 bones
        // exactly 1. Read as deltas those double the whole creature, which the game never
        // shows. The clip-wide distribution decides: essentially all values at 1 and none
        // near 0 is the ratio convention, converted to deltas here.
        void NormaliseAdditiveScale(string stem, FTransform[]?[] deltas)
        {
            int near1 = 0, near0 = 0, total = 0;
            foreach (var keys in deltas)
            {
                if (keys == null) continue;
                foreach (var k in keys)
                    foreach (var v in new[] { k.Scale3D.X, k.Scale3D.Y, k.Scale3D.Z })
                    {
                        total++;
                        if (Math.Abs(v - 1) < 0.02f) near1++;
                        else if (Math.Abs(v) < 0.02f) near0++;
                    }
            }
            if (total == 0 || near1 < 0.95 * total || near0 > 0) return;
            for (var b = 0; b < deltas.Length; b++)
                if (deltas[b] is { } keys)
                    for (var f = 0; f < keys.Length; f++)
                        keys[f].Scale3D = new FVector(keys[f].Scale3D.X - 1, keys[f].Scale3D.Y - 1, keys[f].Scale3D.Z - 1);
            warnings.Add($"{stem}: additive scale stored as a ratio (1 = unchanged) on every bone; converted to the delta convention");
        }

        // An additive delta's translation is near zero; an absolute local pose's is near the
        // bone's rest offset. Samples on bones with a measurable rest offset decide.
        bool StoredAbsolute(FTransform[]?[] tracks)
        {
            int nearRest = 0, total = 0;
            for (var b = 0; b < tracks.Length; b++)
            {
                if (tracks[b] is not { } keys || b >= meshPose.Length) continue;
                var rest = meshPose[b].Translation;
                if (rest.Size() < 1f) continue;
                foreach (var k in keys)
                {
                    total++;
                    if ((k.Translation - rest).Size() < k.Translation.Size()) nearRest++;
                }
            }
            return total > 0 && nearRest >= 0.9 * total;
        }

        FTransform[]?[]? ComposeAdditive(string stem, UAnimSequence seq, FTransform[]?[] locals, int n)
        {
            var kind = seq.AdditiveAnimType;
            if (kind is not (EAdditiveAnimationType.AAT_LocalSpaceBase or EAdditiveAnimationType.AAT_RotationOffsetMeshSpace))
                throw new NotSupportedException($"additive kind {kind} is not implemented");

            var baseName = seq.RefPoseSeq?.Name.Text;
            FTransform[]?[]? basePoses = null;
            switch (seq.RefPoseType)
            {
                case EAdditiveBasePoseType.ABPT_RefPose:
                    break;
                case EAdditiveBasePoseType.ABPT_AnimFrame:
                case EAdditiveBasePoseType.ABPT_AnimScaled:
                    if (baseName != null && !baseName.Equals(stem, StringComparison.OrdinalIgnoreCase) && absolutePoses.TryGetValue(baseName, out var bp))
                        basePoses = bp;
                    else
                        warnings.Add($"{stem}: additive base {seq.RefPoseType} '{baseName}' is not an absolute clip in this set (the pre-additive source is not shipped); composed onto the reference pose");
                    break;
                case EAdditiveBasePoseType.ABPT_LocalAnimFrame:
                    warnings.Add($"{stem}: additive base is a frame of its own pre-additive source (not shipped); composed onto the reference pose");
                    break;
                default:
                    throw new NotSupportedException($"additive base pose type {seq.RefPoseType} is not implemented");
            }

            FTransform BaseAt(int b, int f)
            {
                var keys = basePoses?[b];
                if (keys == null) return meshPose[b];
                var bf = seq.RefPoseType == EAdditiveBasePoseType.ABPT_AnimScaled
                    ? (n > 1 ? (int)Math.Round(f * (keys.Length - 1) / (double)(n - 1)) : 0)
                    : Math.Clamp(seq.RefFrameIndex, 0, keys.Length - 1);
                return keys[bf];
            }

            var count = locals.Length;
            FTransform[]?[]? layer = null;
            if (kind == EAdditiveAnimationType.AAT_LocalSpaceBase)
            {
                layer = new FTransform[]?[count];
                for (var b = 0; b < count; b++)
                {
                    if (locals[b] is not { } deltas) continue;
                    var keys = new FTransform[n];
                    for (var f = 0; f < n; f++)
                    {
                        var basePose = BaseAt(b, f);
                        var d = deltas[f];
                        var y = basePose.Rotation.Inverse() * d.Rotation * basePose.Rotation;
                        var r = meshPose[b].Rotation * y;
                        r.Normalize();
                        keys[f] = new FTransform
                        {
                            Rotation = r,
                            Translation = meshPose[b].Translation + d.Translation,
                            Scale3D = new FVector(
                                meshPose[b].Scale3D.X * (1 + d.Scale3D.X),
                                meshPose[b].Scale3D.Y * (1 + d.Scale3D.Y),
                                meshPose[b].Scale3D.Z * (1 + d.Scale3D.Z)),
                        };
                    }
                    layer[b] = keys;
                }
            }
            var result = new FTransform[count][];
            for (var b = 0; b < count; b++) result[b] = new FTransform[n];
            var msBase = new FQuat[count];
            var msNew = new FQuat[count];
            for (var f = 0; f < n; f++)
            {
                for (var b = 0; b < count; b++) // parents precede children
                {
                    var basePose = BaseAt(b, f);
                    var delta = locals[b]?[f] ?? AdditiveIdentity;
                    if (kind == EAdditiveAnimationType.AAT_LocalSpaceBase)
                    {
                        result[b][f] = ApplyAdditive(basePose, delta);
                        continue;
                    }
                    var parent = boneNodes[b].ParentIndex;
                    msBase[b] = parent >= 0 ? msBase[parent] * basePose.Rotation : basePose.Rotation;
                    msNew[b] = delta.Rotation * msBase[b];
                    var rot = parent >= 0 ? msNew[parent].Inverse() * msNew[b] : msNew[b];
                    rot.Normalize();
                    result[b][f] = new FTransform
                    {
                        Rotation = rot,
                        Translation = basePose.Translation + delta.Translation,
                        Scale3D = new FVector(
                            basePose.Scale3D.X * (1 + delta.Scale3D.X),
                            basePose.Scale3D.Y * (1 + delta.Scale3D.Y),
                            basePose.Scale3D.Z * (1 + delta.Scale3D.Z)),
                    };
                }
            }
            for (var b = 0; b < count; b++) locals[b] = result[b];
            return layer;
        }

        var done = 0;
        foreach (var (stem, animSeq) in loaded)
        {
            Console.Write($"\r  anim {++done}/{loaded.Count}  {stem,-40}");
            try
            {
                var additive = animSeq.AdditiveAnimType != EAdditiveAnimationType.AAT_None;
                var trackMap = animSeq.GetTrackMap();
                var dur = animSeq.SequenceLength > 0 ? animSeq.SequenceLength : Math.Max(animSeq.NumFrames - 1, 1) / 30f;
                var fps = dur > 0 ? Math.Max(animSeq.NumFrames - 1, 1) / dur : 30f;

                var clip = new AnimGlbWriter.ClipData(stem);
                var frames = 0;
                var loops = false;

                switch (animSeq.CompressedDataStructure)
                {
                    case FACLCompressedAnimData aclData:
                    {
                        var atomKeys = DecodeAclAtoms(aclData, skel.Pose, trackMap, animSeq.IsValidAdditive(), out var numSamples, out var wrapOptimized);
                        if (numSamples <= 0) break;

                        // ACL drops the trailing sample of a looping clip (it duplicates the first)
                        loops = wrapOptimized;
                        var numKeys = loops ? numSamples + 1 : numSamples;
                        var clipFps = numKeys > 1 ? (numKeys - 1) / dur : 30f;
                        fps = clipFps;
                        frames = numKeys;
                        var times = Enumerable.Range(0, numKeys).Select(i => i / clipFps).ToArray();

                        var locals = new FTransform[]?[boneNodes.Length];
                        for (var t = 0; t < trackMap.Length; t++)
                        {
                            var boneIdx = MeshBone(trackMap[t].BoneTreeIndex);
                            if (boneIdx < 0) continue;
                            var arr = new FTransform[numKeys];
                            for (var f = 0; f < numSamples; f++)
                                arr[f] = atomKeys[t * numSamples + f];
                            if (loops) arr[numSamples] = arr[0];
                            locals[boneIdx] = arr;
                        }
                        FinishClip(stem, animSeq, clip, locals, times);
                        break;
                    }
                    case FUECompressedAnimData ueData:
                    {
                        // legacy UE key compression: the stream is consecutive per-track segments in
                        // track order, so every track must be read even when it maps to a bone this
                        // skeleton lacks (skipping one would desync all following reads). Per-track
                        // key times differ, so all channels are resampled onto one uniform frame
                        // grid — the per-frame hierarchy chain needs parent and child values at
                        // the same instants.
                        using var reader = new FByteArchive("CompressedByteStream", ueData.CompressedByteStream);
                        var trackList = new List<(int Bone, CAnimTrack Track)>();
                        var maxKeys = 0;
                        for (var t = 0; t < trackMap.Length; t++)
                        {
                            var track = new CAnimTrack();
                            ReadUeTrack(reader, animSeq, ueData, track, t);

                            var boneIdx = MeshBone(trackMap[t].BoneTreeIndex);
                            if (boneIdx < 0) continue;
                            maxKeys = Math.Max(maxKeys, Math.Max(track.KeyPos.Length, track.KeyQuat.Length));
                            if (track.KeyPos.Length > 0 || track.KeyQuat.Length > 0)
                                trackList.Add((boneIdx, track));
                        }
                        // The grid is the sequence's own frame count. Key-reduced tracks carry
                        // fewer keys than frames (key times are frame indices), so a grid sized
                        // from the longest track drops frames whenever every track is reduced.
                        frames = Math.Max(animSeq.NumFrames, 2);
                        if (maxKeys > frames)
                            warnings.Add($"{stem}: a track has {maxKeys} keys for {frames} frames");
                        var fpsNative = fps;
                        fps = (frames - 1) / dur;
                        var times = Enumerable.Range(0, frames).Select(i => i / fps).ToArray();

                        var locals = new FTransform[]?[boneNodes.Length];
                        foreach (var (boneIdx, track) in trackList)
                        {
                            // channels a track has no keys for take the value that means "no
                            // change": the ref pose for absolute clips, the additive identity
                            // (no rotation, zero offset, zero scale delta) for additive ones —
                            // a ref-pose fallback there would be added onto the ref pose again
                            locals[boneIdx] = ResampleTrack(track, additive ? AdditiveIdentity : meshPose[boneIdx], times, fpsNative);
                        }
                        FinishClip(stem, animSeq, clip, locals, times);
                        break;
                    }
                    default:
                        warnings.Add($"{stem}: bone codec {animSeq.CompressedDataStructure?.GetType().Name ?? "none"} unsupported, skipped");
                        continue;
                }

                if (clip.Samplers.Count == 0)
                {
                    warnings.Add($"{stem}: no tracks for bones in this mesh's skeleton, skipped");
                    continue;
                }

                var outPath = Path.Combine(animDir, $"{stem}.glb");
                new AnimGlbWriter(armatureName, boneNodes, baseSkin).Write(outPath, [clip]);
                string? layerFile = null;
                if (layers.TryGetValue(stem, out var lay))
                {
                    var layerClip = new AnimGlbWriter.ClipData($"{stem} [layer]");
                    EmitClipSamplers(layerClip, lay.Locals, lay.Times, boneNodes);
                    var layerDir = Path.Combine(animDir, "layers");
                    Directory.CreateDirectory(layerDir);
                    var layerPath = Path.Combine(layerDir, $"{stem}.glb");
                    new AnimGlbWriter(armatureName, boneNodes, baseSkin).Write(layerPath, [layerClip]);
                    layerFile = Path.GetRelativePath(NameDir(p), layerPath);
                }
                var st = stats.GetValueOrDefault(stem);

                report.Add(new
                {
                    name = stem,
                    file = Path.GetRelativePath(NameDir(p), outPath),
                    frames,
                    fps = (float)Math.Round(fps, 3),
                    duration = (float)Math.Round(dur, 3),
                    playbackDuration = (float)Math.Round(dur / (Math.Abs(animSeq.RateScale) > 1e-4f ? Math.Abs(animSeq.RateScale) : 1f), 3),
                    bonesAnimated = clip.Samplers.Select(s => s.BoneName).Distinct().Count(),
                    additive = additive && !storedAbsoluteClips.Contains(stem),
                    storedAbsolute = storedAbsoluteClips.Contains(stem),
                    loops,
                    assetFrames = animSeq.NumFrames,
                    layer = layerFile,
                    rootTravel = (float)Math.Round(st.RootTravel, 3),
                    seamlessLoop = st.Seamless,
                    rateScale = animSeq.RateScale,
                    suspect = suspects.GetValueOrDefault(stem),
                    additiveBase = additive && !storedAbsoluteClips.Contains(stem)
                        ? new
                        {
                            kind = animSeq.AdditiveAnimType.ToString(),
                            type = animSeq.RefPoseType.ToString(),
                            sequence = animSeq.RefPoseSeq?.Name.Text,
                            frame = animSeq.RefFrameIndex,
                        }
                        : null,
                    forceRootLock = animSeq.GetOrDefault<bool>("bForceRootLock")
                        ? animSeq.GetOrDefault<ERootMotionRootLock>("RootMotionRootLock").ToString() : null,
                    enableRootMotion = animSeq.GetOrDefault<bool>("bEnableRootMotion"),
                    codec = animSeq.CompressedDataStructure switch
                    {
                        FACLCompressedAnimData => "acl",
                        FUECompressedAnimData => "legacy",
                        _ => "unknown",
                    },
                });

            }
            catch (Exception ex)
            {
                warnings.Add($"{stem}: FAILED {ex.GetType().Name}: {ex.Message}");
            }
        }
        Console.WriteLine();

        // debug dump: the mesh bind pose the GLBs are built from, plus the
        // USkeleton bone order and ref pose the clips are indexed against
        WriteJson(Path.Combine(NameDir(p), "json", $"{p.Name}_rest.json"), new
        {
            bind = boneNodes.Select(n => (object)new
            {
                name = n.Name,
                parent = n.ParentIndex,
                translation = n.Translation,
                rotation = n.Rotation,
                scale = n.Scale,
            }).ToArray(),
            skeleton = Enumerable.Range(0, skel.Names.Length).Select(i => (object)new
            {
                name = skel.Names[i],
                parent = skel.Parents[i],
                meshIndex = skelToMesh[i],
                translation = ConvT(skel.Pose[i].Translation),
                rotation = ConvR(skel.Pose[i].Rotation),
                scale = ConvS(skel.Pose[i].Scale3D),
            }).ToArray(),
        });

        // Cross-clip consensus: a bone whose typical length in one clip differs from its
        // typical length across the creature's clips is a decode error (an offset applied
        // twice shows up in a few clips, not all). A consensus that differs from the mesh is
        // the animation rig's own proportion, shown faithfully (Animation retargeting).
        var consensus = new Dictionary<int, float>();
        foreach (var b in clipLengths.Values.SelectMany(m => m.Keys).Distinct())
        {
            var v = clipLengths.Values.Where(m => m.ContainsKey(b)).Select(m => m[b]).OrderBy(x => x).ToArray();
            if (v.Length >= 3) consensus[b] = v[v.Length / 2];
        }
        // Authored squash/stretch moves one or two bones (RockDrake pulls its head in while
        // charging); a decode error is systemic and moves many bones of the clip at once.
        var crossClip = new Dictionary<string, string>();
        var lengthNotes = new Dictionary<string, string>();
        foreach (var (stem, med) in clipLengths)
        {
            var measured = med.Where(kv => consensus.ContainsKey(kv.Key)).ToList();
            var off = measured.Where(kv => Math.Abs(kv.Value - consensus[kv.Key]) / consensus[kv.Key] > 0.3f).ToList();
            if (off.Count == 0) continue;
            var list = string.Join(", ", off.Take(6).Select(kv => $"{boneNames[kv.Key]} x{kv.Value:0.##} (usually x{consensus[kv.Key]:0.##})"));
            // nearly every bone (decode errors moved all of them); a part retracting or
            // collapsing is authored (Achatina hiding 19 of 45, HelperBot death 28 of 88,
            // Tusoteuthis grab 23 of 72, Palaeoctopus camouflage 66 of 120)
            if (off.Count >= 3 && off.Count >= 0.9 * measured.Count)
                crossClip[stem] = $"{off.Count} of {measured.Count} bones off their usual length: {list}";
            else
                lengthNotes[stem] = list;
        }
        foreach (var (stem, why) in crossClip) warnings.Add($"{stem}: SUSPECT {why}");
        var rigDiff = consensus.Where(kv => Math.Abs(kv.Value - 1f) > 0.15f).Select(kv => $"{boneNames[kv.Key]} x{kv.Value:0.##}").ToList();
        if (rigDiff.Count > 0)
            warnings.Add($"animation rig bone lengths differ from the mesh (kept: the game uses clip translations) on: {string.Join(", ", rigDiff)}");

        WriteJson(Path.Combine(NameDir(p), "json", $"{p.Name}_report.json"), new
        {
            dino = p.Name,
            crossClipSuspects = crossClip,
            boneLengthNotes = lengthNotes,
            reviewNotes,
            translationRetargeting = modeCounts,
            mesh = $"{p.Name}.glb",
            joints = baseSkin.JointNames.Length,
            clips = report,
            warnings,
        });
        Console.WriteLine($"animations -> {animDir}/ ({report.Count} clips, {warnings.Count} warnings)");
        await Task.CompletedTask;
        return 0;
    }

    // ------------------------------------------------------- skeleton reference

    private const float RestPosTol = 0.5f; // cm
    private const double RestRotTol = Math.PI / 180.0;

    private static bool SamePose(FTransform a, FTransform b)
    {
        var dx = a.Translation.X - b.Translation.X; var dy = a.Translation.Y - b.Translation.Y; var dz = a.Translation.Z - b.Translation.Z;
        if (dx * dx + dy * dy + dz * dz > RestPosTol * RestPosTol) return false;
        var dot = Math.Abs((double)a.Rotation.X * b.Rotation.X + a.Rotation.Y * b.Rotation.Y +
                           a.Rotation.Z * b.Rotation.Z + a.Rotation.W * b.Rotation.W);
        return 2 * Math.Acos(Math.Min(1.0, dot)) <= RestRotTol;
    }

    private sealed record SkeletonRef(string[] Names, int[] Parents, FTransform[] Pose, byte[]? RetargetModes);

    /// <summary>
    /// Per-bone EBoneTranslationRetargetingMode from the USkeleton's BoneTree property
    /// (TArray&lt;FBoneNode&gt;), read from the raw export: the property stream is unversioned,
    /// BoneTree is its first property, and each element is a one-property struct
    /// (uint16 fragment header, optional zero-mask byte, enum value byte when non-default).
    /// Returns null when the layout does not match (the caller then assumes Animation and warns).
    /// </summary>
    private static byte[]? ReadBoneTreeModes(CUE4Parse.UE4.Assets.IoPackage pkg, byte[] data, int boneCount)
    {
        try
        {
            var exportsSize = pkg.ExportMap.Sum(e => (long)e.CookedSerialSize);
            var skelExport = pkg.ExportMap.First(e => pkg.ResolveObjectIndex(e.ClassIndex)?.Name.Text == "Skeleton");
            var o = (int)(data.Length - exportsSize + (long)skelExport.CookedSerialOffset);
            ushort frag;
            do { frag = BitConverter.ToUInt16(data, o); o += 2; } while ((frag & 0x100) == 0);
            if (BitConverter.ToInt32(data, o) != boneCount) return null;
            o += 4;
            var modes = new byte[boneCount];
            for (var i = 0; i < boneCount; i++)
            {
                frag = BitConverter.ToUInt16(data, o); o += 2;
                var hasZero = (frag & 0x80) != 0;
                var valueNum = frag >> 9;
                if ((frag & 0x7F) != 0 || valueNum != 1) return null; // not the expected one-field struct
                var zeroMask = hasZero ? data[o++] : (byte)0;
                modes[i] = (zeroMask & 1) != 0 ? (byte)0 : data[o++];
            }
            return modes;
        }
        catch (Exception e) when (e is ArgumentException or IndexOutOfRangeException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads a USkeleton's FReferenceSkeleton straight from the package bytes.
    /// The export's tagged properties fail to parse (unversioned schema gap), so
    /// the native tail is located by its shape instead:
    ///     int32 N, N × {FName(int32 nameIdx, int32 number), int32 parent},
    ///     int32 N, N × FTransform(double rot[4], trans[3], scale[3])
    /// with parent = -1 only at bone 0 and every other parent below its child.
    /// Exactly one match is required.
    /// </summary>
    private static SkeletonRef ReadSkeletonRef(DefaultFileProvider provider, string path)
    {
        var pkg = (CUE4Parse.UE4.Assets.AbstractUePackage)provider.LoadPackage($"{path}.uasset");
        var names = pkg.NameMap.Select(n => n.Name).ToArray();
        var data = provider.Files.First(kv => kv.Key.Equals($"{path}.uasset", StringComparison.OrdinalIgnoreCase)).Value.Read();
        int I(int o) => BitConverter.ToInt32(data, o);
        double D(int o) => BitConverter.ToDouble(data, o);

        var hits = new List<SkeletonRef>();
        for (var o = 0; o + 4 <= data.Length; o++)
        {
            var n = I(o);
            if (n < 2 || n > 2048) continue;
            var poseAt = o + 4 + n * 12;
            if (poseAt + 4 + n * 80 > data.Length || I(poseAt) != n) continue;
            var ok = true;
            for (var i = 0; i < n && ok; i++)
            {
                var b = o + 4 + i * 12;
                int ni = I(b), num = I(b + 4), par = I(b + 8);
                ok = ni >= 0 && ni < names.Length && num >= 0 && par >= -1 && par < i && (i == 0) == (par == -1);
            }
            if (!ok) continue;
            var boneNames = new string[n];
            var parents = new int[n];
            var pose = new FTransform[n];
            for (var i = 0; i < n; i++)
            {
                var b = o + 4 + i * 12;
                boneNames[i] = I(b + 4) > 0 ? $"{names[I(b)]}_{I(b + 4) - 1}" : names[I(b)];
                parents[i] = I(b + 8);
                var t = poseAt + 4 + i * 80;
                pose[i] = new FTransform
                {
                    Rotation = new FQuat((float)D(t), (float)D(t + 8), (float)D(t + 16), (float)D(t + 24)),
                    Translation = new FVector((float)D(t + 32), (float)D(t + 40), (float)D(t + 48)),
                    Scale3D = new FVector((float)D(t + 56), (float)D(t + 64), (float)D(t + 72)),
                };
            }
            hits.Add(new SkeletonRef(boneNames, parents, pose,
                pkg is CUE4Parse.UE4.Assets.IoPackage io ? ReadBoneTreeModes(io, data, n) : null));
        }
        if (hits.Count != 1)
            throw new InvalidDataException($"{path}: expected one reference skeleton in the export bytes, found {hits.Count}");
        return hits[0];
    }

    /// <summary>
    /// Physical plausibility of a decoded clip. Creature animation does not scale bones,
    /// and its bone-length changes are smooth; a bone scaled, or a length that is extreme,
    /// constantly off, or jumping, means a decode error (the additive-scale bug showed up
    /// as x2 scale). Root and its direct children carry root motion / pelvis travel and
    /// are exempt from the length test.
    /// </summary>
    private static string? PlausibilityProblem(FTransform[]?[] locals, FTransform[] rest, AnimGlbWriter.BoneNode[] bones, string[] names, bool[] deforms, out string? review)
    {
        review = null;
        var jumps = new List<(int Frame, string Why)>();
        // Decode errors scale many bones at once (the additive-scale bug: x2 on every bone).
        // One or two scaled bones are authored: a throat pouch inflating (Cryolophosaurus
        // x2.5), nostrils flaring, a shoulder pet's root at 0.6. Reported, not failed.
        var scaled = new List<string>();
        // extreme lengths likewise: a doubled offset moves many bones; one bone far from its
        // rest length is an authored reach (Drone c_Back x4.3 while blasting) and the blend's
        // extent gate still catches a creature that visibly blows up
        var extreme = new List<string>();
        for (var b = 0; b < locals.Length; b++)
        {
            if (locals[b] is not { } keys || !deforms[b]) continue;
            foreach (var k in keys)
            {
                var s = k.Scale3D;
                if (Math.Max(Math.Abs(s.X - 1), Math.Max(Math.Abs(s.Y - 1), Math.Abs(s.Z - 1))) > 0.25f)
                {
                    scaled.Add($"bone {names[b]} scaled to ({s.X:0.##}, {s.Y:0.##}, {s.Z:0.##})");
                    break;
                }
            }
            var parent = bones[b].ParentIndex;
            if (parent < 0 || bones[parent].ParentIndex < 0) continue;
            var restLen = rest[b].Translation.Size();
            if (restLen < 1f) continue; // < 1 cm: ratios meaningless
            // Authored squash/stretch is smooth (Dodo-eat compresses its neck to 0.36 and
            // eases back). Decode errors are extreme, constant (an offset added twice is
            // x2 on every frame) or discontinuous.
            var ratios = keys.Select(k => k.Translation.Size() / restLen).ToArray();
            var lo = ratios.Min();
            var hi = ratios.Max();
            if (lo < 0.05f || hi > 4f)
                extreme.Add($"bone {names[b]} length x{(lo < 0.25f ? lo : hi):0.##} of rest");
            for (var f = 1; f < ratios.Length; f++)
                if (Math.Abs(ratios[f] - ratios[f - 1]) > 0.4f)
                {
                    jumps.Add((f, $"bone {names[b]} length jumps x{ratios[f - 1]:0.##} -> x{ratios[f]:0.##} between frames {f - 1} and {f}"));
                    break;
                }
        }
        // A decode error is systemic: several bones jump together. One bone flicking for a
        // few frames is in the source (Therizinosaurus Idle_Death_Lft claw, checked in
        // renders: the hand stays intact); it is reported for review, not failed.
        // Systemic means nearly every bone (90%): every decode error seen so far moved every
        // bone (additive scale x2, offsets applied twice: LanternBird 125 of 125). Authored
        // motion moves a part, sometimes a large one, and was checked frame by frame with
        // the mesh intact: Cat_Attack_Claw neck, Diplocaulus startle, Daeodon/Equus/Stag eye
        // helpers x2.5, DarkPegasus and Ichthyornis death snaps, BogSpider legs folding,
        // Palaeoctopus_Camo_Loop_01 curling its arms into a rock shape, 55% of its bones.
        var systemic = Math.Max(3, (int)Math.Ceiling(0.9 * deforms.Count(d => d)));
        if (scaled.Count >= systemic) return $"{scaled.Count} bones scaled: {string.Join("; ", scaled.Take(3))}";
        if (extreme.Count >= systemic) return $"{extreme.Count} bones far from their rest length: {string.Join("; ", extreme.Take(3))}";
        if (jumps.Count >= systemic) return $"{jumps.Count} bones jump in length: {string.Join("; ", jumps.Take(3).Select(j => j.Why))}";
        var notes = scaled.Concat(extreme).Concat(jumps.Select(j => j.Why)).ToList();
        review = notes.Count > 0 ? string.Join("; ", notes) : null;
        return null;
    }

    /// <summary>
    /// Chaining facts about a finished (absolute) clip: how far the root and the bones
    /// directly under it travel from the first frame (metres; deaths, pounces and jumps
    /// move the whole creature), and whether the last frame matches the first (a clip
    /// that can repeat without a pop).
    /// </summary>
    private static (double RootTravel, bool Seamless) ClipStats(FTransform[]?[] locals, AnimGlbWriter.BoneNode[] bones)
    {
        double travel = 0;
        var seamless = true;
        for (var b = 0; b < locals.Length; b++)
        {
            if (locals[b] is not { Length: > 1 } keys) continue;
            var parent = bones[b].ParentIndex;
            if (parent < 0 || bones[parent].ParentIndex < 0)
                foreach (var k in keys)
                    travel = Math.Max(travel, (k.Translation - keys[0].Translation).Size() * UnitScale);
            var a = keys[0];
            var z = keys[^1];
            var dot = Math.Abs((double)a.Rotation.X * z.Rotation.X + a.Rotation.Y * z.Rotation.Y + a.Rotation.Z * z.Rotation.Z + a.Rotation.W * z.Rotation.W);
            if (2 * Math.Acos(Math.Min(1.0, dot)) > 2 * Math.PI / 180 || (a.Translation - z.Translation).Size() > 1f)
                seamless = false;
        }
        return (travel, seamless);
    }

    /// <summary>The additive delta that changes nothing (UE stores additive scale as a delta from 1).</summary>
    private static readonly FTransform AdditiveIdentity = new()
    {
        Rotation = FQuat.Identity,
        Translation = FVector.ZeroVector,
        Scale3D = FVector.ZeroVector,
    };

    /// <summary>Local-space additive delta layered onto a base pose (UE AAT_LocalSpaceBase accumulate).</summary>
    private static FTransform ApplyAdditive(FTransform basePose, FTransform delta)
    {
        // additive scale is stored as a delta from 1 (0 = unchanged)
        return new FTransform
        {
            Rotation = delta.Rotation * basePose.Rotation,
            Translation = basePose.Translation + delta.Translation,
            Scale3D = new FVector(
                basePose.Scale3D.X * (1 + delta.Scale3D.X),
                basePose.Scale3D.Y * (1 + delta.Scale3D.Y),
                basePose.Scale3D.Z * (1 + delta.Scale3D.Z)),
        };
    }

    /// <summary>
    /// Decodes an ACL stream into absolute local atom transforms, one block of
    /// numSamples per track (atomKeys[track * numSamples + sample]). The ref pose
    /// is padded so tracks authored against bones this mesh lacks (the live rig
    /// has extra face bones) never make the native code read out of bounds; those
    /// tracks decode to garbage and callers filter them on the bone count.
    /// </summary>
    private static FTransform[] DecodeAclAtoms(FACLCompressedAnimData aclData, FTransform[] refPose, FTrackToSkeletonMap[] trackMap, bool zeroDefaultScale, out int numSamples, out bool wrapOptimized)
    {
        using var tracks = aclData.GetCompressedTracks();
        var header = tracks.GetTracksHeader();
        numSamples = (int)header.NumSamples;
        wrapOptimized = header.GetIsWrapOptimized();
        if (numSamples <= 0) return [];
        // default scale 0 switches the native writer to constant-default mode:
        // additive streams read it as "no scale change", and un-animated subtracks
        // then emit the stream's stored defaults instead of the handed-in ref pose
        if (zeroDefaultScale) tracks.SetDefaultScale(0);

        var pose = refPose;
        var maxBone = trackMap.Length > 0 ? trackMap.Max(m => m.BoneTreeIndex) : -1;
        if (maxBone >= pose.Length) Array.Resize(ref pose, maxBone + 1);

        var atomKeys = new FTransform[Math.Max(trackMap.Length, (int)header.NumTracks) * numSamples];
        unsafe
        {
            fixed (FTransform* refPosePtr = pose)
            fixed (FTrackToSkeletonMap* trackMapPtr = trackMap)
            fixed (FTransform* atomKeysPtr = atomKeys)
            {
                nReadACLData(tracks.Handle, refPosePtr, trackMapPtr, atomKeysPtr);
            }
        }
        return atomKeys;
    }

    private static void ReadUeTrack(FByteArchive reader, UAnimSequence animSeq, FUECompressedAnimData ueData, CAnimTrack track, int trackIndex)
    {
        if (ueData.KeyEncodingFormat == AnimationKeyFormat.AKF_PerTrackCompression)
            AnimConverter.ReadPerTrackData(reader, animSeq, track, trackIndex);
        else
            AnimConverter.ReadKeyLerpData(reader, animSeq, track, trackIndex, ueData.KeyEncodingFormat == AnimationKeyFormat.AKF_VariableKeyLerp);
    }

    // ---------------------------------------------------------------- conversions
    // Same axis convention as CUE4Parse's glTF writer (SwapYZ), so animation
    // GLBs and the base mesh GLB share one coordinate space.

    // Fills atomKeys[track * numSamples + sample] with decoded local transforms
    // (same entry point CUE4Parse's legacy anim converter uses).
    [DllImport(ACLNative.LIB_NAME)]
    private static unsafe extern void nReadACLData(IntPtr compressedTracks, FTransform* inRefPoses, FTrackToSkeletonMap* inTrackToSkeletonMap, FTransform* outAtom);

    private static float[] ConvT(FVector v) => [v.X * UnitScale, v.Z * UnitScale, v.Y * UnitScale];

    private static float[] ConvR(FQuat q)
    {
        var len = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        if (len < 1e-6f) return [0, 0, 0, 1];
        return [q.X / len, q.Z / len, q.Y / len, -q.W / len];
    }

    private static float[] ConvS(FVector s) => [s.X, s.Z, s.Y];

    /// <summary>
    /// Emits decoded local transforms as glTF channels, converted to glTF space.
    /// The engine skins with these locals against the mesh's own inverse bind
    /// matrices, which is exactly what a glTF viewer does with the base rig.
    /// Bones without a track keep the rest pose (no channel).
    /// </summary>
    private static void EmitClipSamplers(AnimGlbWriter.ClipData clip, FTransform[]?[] locals, float[] times, AnimGlbWriter.BoneNode[] bones)
    {
        for (var b = 0; b < bones.Length; b++)
        {
            if (locals[b] is not { } keys) continue;
            var tRows = keys.Select(k => ConvT(k.Translation)).ToArray();
            var rRows = new float[keys.Length][];
            for (var f = 0; f < keys.Length; f++)
            {
                var q = ConvR(keys[f].Rotation);
                // keep consecutive quaternions in one hemisphere so linear interpolation takes the short arc
                if (f > 0 && q[0] * rRows[f - 1][0] + q[1] * rRows[f - 1][1] + q[2] * rRows[f - 1][2] + q[3] * rRows[f - 1][3] < 0)
                    q = [-q[0], -q[1], -q[2], -q[3]];
                rRows[f] = q;
            }
            var sRows = keys.Select(k => ConvS(k.Scale3D)).ToArray();
            clip.Samplers.Add(new AnimGlbWriter.BoneSampler(bones[b].Name, "translation", times, tRows));
            clip.Samplers.Add(new AnimGlbWriter.BoneSampler(bones[b].Name, "rotation", times, rRows));
            if (sRows.Any(s => MathF.Abs(s[0] - 1) > 1e-4f || MathF.Abs(s[1] - 1) > 1e-4f || MathF.Abs(s[2] - 1) > 1e-4f))
                clip.Samplers.Add(new AnimGlbWriter.BoneSampler(bones[b].Name, "scale", times, sRows));
        }
    }

    /// <summary>Legacy key track sampled onto the clip's uniform frame grid (UE decompression interpolates the same way).</summary>
    private static FTransform[] ResampleTrack(CAnimTrack track, FTransform fallback, float[] times, float fps)
    {
        var result = new FTransform[times.Length];
        var posT = ToSeconds(track.KeyPosTime, track.KeyPos.Length, fps, times[^1]);
        var quatT = ToSeconds(track.KeyQuatTime, track.KeyQuat.Length, fps, times[^1]);
        var scaleT = ToSeconds(track.KeyScaleTime, track.KeyScale.Length, fps, times[^1]);
        for (var f = 0; f < times.Length; f++)
        {
            var pose = fallback;
            if (track.KeyPos.Length > 0) pose.Translation = SampleLerp(track.KeyPos, posT, times[f], pose.Translation);
            if (track.KeyQuat.Length > 0) pose.Rotation = SampleSlerp(track.KeyQuat, quatT, times[f], pose.Rotation);
            if (track.KeyScale.Length > 0) pose.Scale3D = SampleLerp(track.KeyScale, scaleT, times[f], pose.Scale3D);
            result[f] = pose;
        }
        return result;
    }

    /// <summary>Legacy key times are frame indices; convert to seconds at the stream's rate.
    /// Tracks without usable times (absent or all zero) spread uniformly over the duration.</summary>
    private static float[] ToSeconds(float[]? keyTimes, int count, float fps, float dur)
    {
        if (keyTimes is { Length: > 0 } && keyTimes.Length == count && keyTimes.Any(x => x > 0f))
            return keyTimes.Select(x => x / fps).ToArray();
        return count > 1
            ? Enumerable.Range(0, count).Select(i => dur * i / (count - 1)).ToArray()
            : [0f];
    }

    private static FVector SampleLerp(FVector[] values, float[]? keyTimes, float t, FVector fallback)
    {
        if (values.Length == 0 || keyTimes is not { Length: > 0 } || keyTimes.Length != values.Length) return fallback;
        if (t <= keyTimes[0]) return values[0];
        if (t >= keyTimes[^1]) return values[^1];
        var i = Array.BinarySearch(keyTimes, t);
        if (i >= 0) return values[i];
        i = ~i;
        var a = values[i - 1];
        var b = values[i];
        var w = (t - keyTimes[i - 1]) / (keyTimes[i] - keyTimes[i - 1]);
        return new FVector(a.X + (b.X - a.X) * w, a.Y + (b.Y - a.Y) * w, a.Z + (b.Z - a.Z) * w);
    }

    private static FQuat SampleSlerp(FQuat[] values, float[]? keyTimes, float t, FQuat fallback)
    {
        if (values.Length == 0 || keyTimes is not { Length: > 0 } || keyTimes.Length != values.Length) return fallback;
        if (t <= keyTimes[0]) return values[0];
        if (t >= keyTimes[^1]) return values[^1];
        var i = Array.BinarySearch(keyTimes, t);
        if (i >= 0) return values[i];
        i = ~i;
        var a = values[i - 1];
        var b = values[i];
        var w = (t - keyTimes[i - 1]) / (keyTimes[i] - keyTimes[i - 1]);
        var dot = (double)a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W;
        var sign = dot < 0 ? -1f : 1f;
        // nlerp: within a fraction of a degree of the true slerp at these key densities
        var x = a.X + (sign * b.X - a.X) * w;
        var y = a.Y + (sign * b.Y - a.Y) * w;
        var z = a.Z + (sign * b.Z - a.Z) * w;
        var q = a.W + (sign * b.W - a.W) * w;
        var len = MathF.Sqrt(x * x + y * y + z * z + q * q);
        return new FQuat(x / len, y / len, z / len, q / len);
    }

    // ---------------------------------------------------------------- helpers

    private static IEnumerable<string> ResolveAssetStems(
        DefaultFileProvider provider, DinoProfile p, string dir, List<string> include)
    {
        var prefix = $"{p.Root}/{(string.IsNullOrEmpty(dir) ? "" : dir + "/")}".ToLowerInvariant();
        return provider.Files.Keys
            .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                        && k.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase))
            .Select(k => Path.GetFileNameWithoutExtension(k))
            .Where(stem => DinoProfile.Matches(stem, include))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.Ordinal);
    }

    private static void WriteSkeletonJson(string path, FReferenceSkeleton skel)
    {
        var info = skel.FinalRefBoneInfo;
        var pose = skel.FinalRefBonePose;
        WriteJson(path, new
        {
            bones = Enumerable.Range(0, info.Length).Select(i => new
            {
                name = info[i].Name.Text,
                parent = info[i].ParentIndex,
                location = new[] { pose[i].Translation.X, pose[i].Translation.Y, pose[i].Translation.Z },
                rotation = new[] { pose[i].Rotation.X, pose[i].Rotation.Y, pose[i].Rotation.Z, pose[i].Rotation.W },
                scale = new[] { pose[i].Scale3D.X, pose[i].Scale3D.Y, pose[i].Scale3D.Z },
            }),
        });
    }

    private static void WriteSkeletonJson(string path, MeshBoneDto[] bones)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        WriteJson(path, new
        {
            bones = bones.Select(b => new
            {
                name = b.Name,
                parent = b.ParentIndex,
                location = new[] { b.Transform.Translation.X, b.Transform.Translation.Y, b.Transform.Translation.Z },
                rotation = new[] { b.Transform.Rotation.X, b.Transform.Rotation.Y, b.Transform.Rotation.Z, b.Transform.Rotation.W },
                scale = new[] { b.Transform.Scale3D.X, b.Transform.Scale3D.Y, b.Transform.Scale3D.Z },
            }),
        });
    }

    private static void WriteJson(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(value, new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        }));
    }
}
