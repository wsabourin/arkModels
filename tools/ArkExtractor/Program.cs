using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using CUE4Parse.ACL;
using CUE4Parse.Compression;
using CUE4Parse.FileProvider;
using CUE4Parse.MappingsProvider.Usmap;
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
            Console.Error.WriteLine(ex.StackTrace?.Split('\n').FirstOrDefault());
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

        var colors = Colors.Read(provider, manifest.ColorSet, Path.Combine(NameDir(plan), "source"));
        foreach (var w in colors.Warnings) Console.WriteLine($"  colors: {w}");
        WriteJson(Path.Combine(NameDir(plan), "json", $"{plan.Name}_colors.json"), colors);
        Console.WriteLine($"colors: {colors.Regions.Count} regions ({string.Join(", ", colors.Regions.Select(r => $"{r.Index} {r.Name}"))}), " +
                          $"unused [{string.Join(",", colors.UnusedRegions)}], table {colors.Table.Count} colours");

        var gameDir = Environment.GetEnvironmentVariable("ARK_GAME_DIR") ?? DefaultGameDir;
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

        // decode each clip against the skeleton ref pose and write the GLBs
        int MeshBone(int skelIdx) => skelIdx >= 0 && skelIdx < skelToMesh.Length ? skelToMesh[skelIdx] : -1;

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
                                arr[f] = additive ? ApplyAdditive(meshPose[boneIdx], atomKeys[t * numSamples + f]) : atomKeys[t * numSamples + f];
                            if (loops) arr[numSamples] = arr[0];
                            locals[boneIdx] = arr;
                        }
                        EmitClipSamplers(clip, locals, times, boneNodes);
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
                        for (var t = 0; t < trackMap.Length; t++)
                        {
                            var track = new CAnimTrack();
                            ReadUeTrack(reader, animSeq, ueData, track, t);

                            var boneIdx = MeshBone(trackMap[t].BoneTreeIndex);
                            if (boneIdx < 0) continue;
                            frames = Math.Max(frames, Math.Max(track.KeyPos.Length, track.KeyQuat.Length));
                            if (track.KeyPos.Length > 0 || track.KeyQuat.Length > 0)
                                trackList.Add((boneIdx, track));
                        }
                        if (frames < 2) frames = 2;
                        // the uniform grid must span the full duration; the key-count
                        // derived rate is authoritative over the sequence header's fps
                        var fpsNative = fps;
                        fps = (frames - 1) / dur;
                        var times = Enumerable.Range(0, frames).Select(i => i / fps).ToArray();

                        var locals = new FTransform[]?[boneNodes.Length];
                        foreach (var (boneIdx, track) in trackList)
                        {
                            var keys = ResampleTrack(track, meshPose[boneIdx], times, fpsNative);
                            if (additive) keys = keys.Select(k => ApplyAdditive(meshPose[boneIdx], k)).ToArray();
                            locals[boneIdx] = keys;
                        }
                        EmitClipSamplers(clip, locals, times, boneNodes);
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

                report.Add(new
                {
                    name = stem,
                    file = Path.GetRelativePath(NameDir(p), outPath),
                    frames,
                    fps = (float)Math.Round(fps, 3),
                    duration = (float)Math.Round(dur, 3),
                    bonesAnimated = clip.Samplers.Select(s => s.BoneName).Distinct().Count(),
                    additive,
                    loops,
                });
                if (additive) warnings.Add($"{stem}: additive animation, layered onto the reference pose");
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

    private sealed record SkeletonRef(string[] Names, int[] Parents, FTransform[] Pose);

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
            hits.Add(new SkeletonRef(boneNames, parents, pose));
        }
        if (hits.Count != 1)
            throw new InvalidDataException($"{path}: expected one reference skeleton in the export bytes, found {hits.Count}");
        return hits[0];
    }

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
