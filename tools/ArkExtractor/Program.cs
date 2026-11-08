using System.Text.Json;
using System.Text.Json.Serialization;
using CUE4Parse.Compression;
using CUE4Parse.FileProvider;
using CUE4Parse.MappingsProvider.Usmap;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse.UE4.Assets.Exports.Material;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Objects.Core.Math;
using CUE4Parse.UE4.Versions;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Animations;
using CUE4Parse_Conversion.Dto;
using CUE4Parse_Conversion.Options;
using Serilog;

namespace ArkExtractor;

public static class Program
{
    private const string DefaultGameDir =
        "~/.local/share/Steam/steamapps/common/ARK Survival Ascended";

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

        if (args.Length < 2) { Usage(); return 2; }
        var profile = DinoProfile.Load(args[1]);
        _outRoot = Environment.GetEnvironmentVariable("ARK_OUT_DIR") ?? _outRoot;

        try
        {
            return verb switch
            {
                "dino" => await RunDino(profile),
                "mesh" => await RunMesh(profile, texturesAndMaterials: false),
                "textures" => await RunTexturesOnly(profile),
                "anims" => await RunAnims(profile),
                _ => Usage(),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.GetType().Name}: {ex.Message}");
            Console.Error.WriteLine(ex.StackTrace?.Split('\n').FirstOrDefault());
            return 1;
        }
    }

    private static int Usage()
    {
        Console.Error.WriteLine("""
            usage: ArkExtractor <verb> [args]
              dino      <profile.json>    full extraction: mesh + textures + materials + animations
              mesh      <profile.json>    skeletal mesh -> glb (textures/materials included)
              textures  <profile.json>    standalone texture PNGs
              anims     <profile.json>    animation clips -> per-clip glb (requires mesh step first)
              search    <substring> [n]   list matching package paths
            env: ARK_GAME_DIR, ARK_OUT_DIR, ARK_USMAP
            """);
        return 2;
    }

    // ---------------------------------------------------------------- provider

    private static DefaultFileProvider BuildProvider()
    {
        var gameDir = Environment.GetEnvironmentVariable("ARK_GAME_DIR") ?? DefaultGameDir;
        var paks = Path.Combine(gameDir, "ShooterGame", "Content", "Paks");
        if (!Directory.Exists(paks))
            throw new DirectoryNotFoundException($"Pak directory not found: {paks} (set ARK_GAME_DIR)");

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

    private static string NameDir(DinoProfile p) => Path.Combine(_outRoot, p.Name);

    // ---------------------------------------------------------------- mesh

    private static async Task<int> RunDino(DinoProfile p)
    {
        var rc = await RunMesh(p, texturesAndMaterials: true);
        if (rc != 0) return rc;
        return await RunAnims(p);
    }

    private static async Task<int> RunMesh(DinoProfile p, bool texturesAndMaterials)
    {
        using var provider = BuildProvider();
        var meshPath = $"{p.Root}/{p.Mesh}"; // no extension: the loader parses a trailing ".x" as an export name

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
            foreach (var section in p.Textures)
                foreach (var stem in ResolveAssetStems(provider, p, section.Dir, section.Include))
                {
                    var ap = $"{p.Root}/{(string.IsNullOrEmpty(section.Dir) ? "" : section.Dir + "/")}{stem}";
                    if (provider.TryLoadPackageObject<UTexture2D>(ap, out var tex))
                    {
                        session.Add(tex);
                        textureNames.Add(stem);
                    }
                    else Console.Error.WriteLine($"  texture not found: {ap}");
                }

            foreach (var section in p.Materials)
                foreach (var stem in ResolveAssetStems(provider, p, section.Dir, section.Include))
                {
                    var ap = $"{p.Root}/{(string.IsNullOrEmpty(section.Dir) ? "" : section.Dir + "/")}{stem}";
                    if (provider.TryLoadPackageObject<UMaterialInterface>(ap, out var mat))
                        session.Add(mat);
                }
        }

        var rawDir = Path.Combine(NameDir(p), "_raw");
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
                if (!File.Exists(dest)) { File.Copy(f, dest); pngCount++; }
            }
        }
        Console.WriteLine($"textures -> textures/*.png ({pngCount})");
        return 0;
    }

    private static async Task<int> RunTexturesOnly(DinoProfile p)
    {
        var rc = await RunMesh(p, texturesAndMaterials: true);
        Console.WriteLine("(textures are exported as part of the mesh run; see output/<name>/textures/)");
        return rc;
    }

    // ---------------------------------------------------------------- animations

    private static async Task<int> RunAnims(DinoProfile p)
    {
        using var provider = BuildProvider();

        var baseGlb = Path.Combine(NameDir(p), $"{p.Name}.glb");
        if (!File.Exists(baseGlb))
            throw new InvalidOperationException($"Run the mesh step first — {baseGlb} provides the bind matrices.");
        var baseSkin = GlbReader.ReadFirstSkin(baseGlb);
        Console.WriteLine($"base skin: {baseSkin.JointNames.Length} joints");

        var skelPath = $"{p.Root}/{p.Skeleton}";
        if (!provider.TryLoadPackageObject<USkeleton>(skelPath, out var skeleton))
            throw new InvalidDataException($"Skeleton not found: {skelPath}");
        var bones = new SkeletonDto(skeleton, GltfOptions).Bones;

        var boneNodes = bones.Select(b => new AnimGlbWriter.BoneNode(
            b.Name,
            b.ParentIndex,
            ConvT(b.Transform.Translation),
            ConvR(b.Transform.Rotation),
            ConvS(b.Transform.Scale3D))).ToArray();

        var armatureName = $"{Path.GetFileName(p.Mesh)}.ao"; // mirrors CUE4Parse's glTF armature node naming

        // enumerate candidate animation packages
        var animCfg = p.Animations ?? throw new InvalidDataException("profile has no animations section");
        var animPrefix = $"{p.Root}/{animCfg.Dir}/".ToLowerInvariant();
        var candidates = provider.Files.Keys
            .Where(k => k.StartsWith(animPrefix, StringComparison.OrdinalIgnoreCase)
                        && k.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase))
            .Select(k => (Key: k, Stem: Path.GetFileNameWithoutExtension(k)))
            .Where(x => DinoProfile.Matches(x.Stem, animCfg.Include) && !DinoProfile.Matches(x.Stem, animCfg.Exclude))
            .OrderBy(x => x.Stem, StringComparer.OrdinalIgnoreCase)
            .ToList();
        Console.WriteLine($"{candidates.Count} animation candidates");

        var animDir = Path.Combine(NameDir(p), "anims");
        Directory.CreateDirectory(animDir);

        var report = new List<object>();
        var warnings = new List<string>();
        var done = 0;
        foreach (var (key, stem) in candidates)
        {
            Console.Write($"\r  anim {++done}/{candidates.Count}  {stem,-40}");
            try
            {
                if (!provider.TryLoadPackageObject<UAnimSequence>(
                        key[..^".uasset".Length], out var animSeq))
                {
                    warnings.Add($"{stem}: not a UAnimSequence, skipped");
                    continue;
                }

                var animSet = animSeq.ConvertAnims();
                if (animSet.Sequences.Count == 0) { warnings.Add($"{stem}: no sequences, skipped"); continue; }
                var seq = animSet.Sequences[0];

                var fps = seq.FramesPerSecond is > 0 and < 1000 ? seq.FramesPerSecond : 30f;
                var dur = seq.AnimEndTime > 0 ? seq.AnimEndTime : seq.NumFrames / fps;
                var frames = Math.Max(2, (int)MathF.Ceiling(dur * fps));

                var clip = new AnimGlbWriter.ClipData(stem,
                    Enumerable.Range(0, frames).Select(i => i / fps).ToArray());

                for (var b = 0; b < bones.Length; b++)
                {
                    var bone = bones[b];
                    var hasTrack = b < seq.Tracks.Count && seq.OriginalSequence.FindTrackForBoneIndex(b) >= 0;
                    if (!hasTrack) continue;

                    var tRows = new float[frames][];
                    var rRows = new float[frames][];
                    var sRows = new float[frames][];
                    var nonUnitScale = false;

                    for (var f = 0; f < frames; f++)
                    {
                        var q = bone.Transform.Rotation;
                        var pPos = bone.Transform.Translation;
                        var s = bone.Transform.Scale3D;

                        var localFrame = dur > 0 ? f * (seq.NumFrames / dur) : 0f;
                        seq.Tracks[b].GetBoneTransform(localFrame, seq.NumFrames, ref q, ref pPos, ref s);

                        tRows[f] = ConvT(pPos);
                        rRows[f] = ConvR(q);
                        sRows[f] = ConvS(s);
                        if (MathF.Abs(s.X - 1) > 1e-4 || MathF.Abs(s.Y - 1) > 1e-4 || MathF.Abs(s.Z - 1) > 1e-4)
                            nonUnitScale = true;
                    }

                    clip.Channels.Add(new AnimGlbWriter.BoneChannel(bone.Name)
                    {
                        Translation = tRows,
                        Rotation = rRows,
                        Scale = nonUnitScale ? sRows : null,
                    });
                }

                if (clip.Channels.Count == 0) { warnings.Add($"{stem}: no animating bones, skipped"); continue; }

                var outPath = Path.Combine(animDir, $"{stem}.glb");
                new AnimGlbWriter(armatureName, boneNodes, baseSkin).Write(outPath, [clip]);

                report.Add(new
                {
                    name = stem,
                    file = Path.GetRelativePath(NameDir(p), outPath),
                    frames,
                    fps = (float)Math.Round(fps, 3),
                    duration = (float)Math.Round(dur, 3),
                    bonesAnimated = clip.Channels.Count,
                    additive = seq.IsAdditive,
                });
                if (seq.IsAdditive) warnings.Add($"{stem}: additive animation — bake before use if it looks offset");
            }
            catch (Exception ex)
            {
                warnings.Add($"{stem}: FAILED {ex.GetType().Name}: {ex.Message}");
            }
        }
        Console.WriteLine();

        WriteJson(Path.Combine(NameDir(p), "json", $"{p.Name}_report.json"), new
        {
            dino = p.Name,
            mesh = $"{p.Name}.glb",
            joints = baseSkin.JointNames.Length,
            clips = report,
            warnings,
        });
        Console.WriteLine($"animations -> {animDir}/ ({report.Count} clips, {warnings.Count} warnings)");
        await Task.CompletedTask;
        return 0;
    }

    // ---------------------------------------------------------------- conversions
    // Same axis convention as CUE4Parse's glTF writer (SwapYZ), so animation
    // GLBs and the base mesh GLB share one coordinate space.

    private static float[] ConvT(FVector v) => [v.X * UnitScale, v.Z * UnitScale, v.Y * UnitScale];

    private static float[] ConvR(FQuat q)
    {
        var len = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        if (len < 1e-6f) return [0, 0, 0, 1];
        return [q.X / len, q.Z / len, q.Y / len, -q.W / len];
    }

    private static float[] ConvS(FVector s) => [s.X, s.Z, s.Y];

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
