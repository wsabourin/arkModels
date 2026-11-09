using System;
using System.Collections.Generic;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse.UE4.Assets.Exports.Engine;
using CUE4Parse.UE4.Assets.Exports.Nanite;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse.UE4.Assets.Objects;
using CUE4Parse.UE4.Assets.Objects.Properties;
using CUE4Parse.UE4.Assets.Readers;
using CUE4Parse.UE4.Exceptions;
using CUE4Parse.UE4.Objects.Core.Math;
using CUE4Parse.UE4.Objects.Core.Misc;
using CUE4Parse.UE4.Objects.Meshes;
using CUE4Parse.UE4.Objects.Engine;
using CUE4Parse.UE4.Objects.UObject;
using CUE4Parse.UE4.Versions;
using Newtonsoft.Json;

namespace CUE4Parse.UE4.Assets.Exports.SkeletalMesh;

public partial class USkeletalMesh : USkinnedAsset
{
    public FBoxSphereBounds ImportedBounds { get; private set; }
    public byte NumVertexColorChannels { get; private set; }
    public bool bEnablePerPolyCollision { get; private set; }

    public override void Deserialize(FAssetArchive Ar, long validPos)
    {
        if (Ar.Game == GAME_WorldofJadeDynasty) Ar.Position += 8;
        if (Ar.Game == GAME_ARKSurvivalAscended)
        {
            // Public ASA .usmap mappings predate the engine-fork class changes, so unversioned property
            // deserialization can desync partway through the header. ASA also serializes the strip flags,
            // bounds and material array through the property (record) stream, leaving the manual stream as
            // skeleton + cooked LOD models; that stream is locatable because the reference skeleton is
            // self-verifying (parent chain + pose array count). Recover by parsing it directly.
            var propsStart = Ar.Position;
            try
            {
                base.Deserialize(Ar, validPos);
            }
            catch (ParserException) when (FindArkRenderStream(Ar, propsStart, validPos) is long renderStreamPos)
            {
                DeserializeArkRenderData(Ar, propsStart, renderStreamPos, validPos);
                return;
            }
        }
        else
        {
            base.Deserialize(Ar, validPos);
        }

        LODInfo = GetOrDefault<FSkeletalMeshLODGroupSettings[]?>(nameof(LODInfo)) ?? GetOrDefault<FSkeletalMeshLODGroupSettings[]>("SourceModels");
        bHasVertexColors = GetOrDefault<bool>(nameof(bHasVertexColors));
        NumVertexColorChannels = GetOrDefault<byte>(nameof(NumVertexColorChannels));
        MorphTargets = GetOrDefault(nameof(MorphTargets), Array.Empty<FPackageIndex>());
        Sockets = GetOrDefault(nameof(Sockets), Array.Empty<FPackageIndex>());
        Skeleton = GetOrDefault(nameof(Skeleton), new FPackageIndex());
        bEnablePerPolyCollision = GetOrDefault<bool>(nameof(bEnablePerPolyCollision));
        PhysicsAsset = GetOrDefault(nameof(PhysicsAsset), new FPackageIndex());
        AssetUserData = GetOrDefault(nameof(AssetUserData), Array.Empty<FPackageIndex>());

        var stripDataFlags = new FStripDataFlags(Ar);

        if (Ar.Game == GAME_Dishonored && Ar.Ver >= EUnrealEngineObjectUE3Version.ADDED_SCALES2)
        {
            Ar.SkipFName(); // m_BoneName
            if (Ar.Ver >= EUnrealEngineObjectUE3Version.OPTIMIZED_ANIMSEQ) Ar.Position += sizeof(float) * 3; // FVector - m_Offset
            Ar.Position += sizeof(float); // float - m_fRadius
        }

        ImportedBounds = new FBoxSphereBounds(Ar);
        Bounds = ImportedBounds;

        if (Ar.Ver < EUnrealEngineObjectUE3Version.DeprecatedPointer)
        {
            Ar.Position += sizeof(int); // FPackageIndex
        }

        if (Ar.Game < GAME_UE4_0)
        {
            Materials = Ar.ReadArray(() => new FPackageIndex(Ar));

            SkeletalMaterials = new FSkeletalMaterial[Materials.Length];
            for (var i = 0; i < Materials.Length; i++)
            {
                SkeletalMaterials[i] = new FSkeletalMaterial(Materials[i]);
            }

            Ar.Position += sizeof(float) * 3; // FVector - MeshOrigin
            Ar.Position += sizeof(float) * 3; // FRotator - RotOrigin
            if (Ar.Game == GAME_Dishonored && Ar.Ver >= EUnrealEngineObjectUE3Version.FIXCLAMP_NON_TONEMAP)
            {
                Ar.SkipArray<byte>();
            }
        }
        else
        {
            SkeletalMaterials = Ar.ReadArray(() => new FSkeletalMaterial(Ar));
            Materials = new FPackageIndex?[SkeletalMaterials.Length];
            for (var i = 0; i < Materials.Length; i++)
            {
                Materials[i] = SkeletalMaterials[i].MaterialInterface;
            }
        }

        if (Ar.Game is GAME_LordOfMysteries) CustomGameData = Ar.ReadArray(() => new FSkeletalMaterial(Ar));

        ReferenceSkeleton = new FReferenceSkeleton(Ar);
        if (Ar.Game < GAME_UE4_0)
        {
            Ar.Position += sizeof(int); // int - SkeletalDepth
        }

        if (FSkeletalMeshCustomVersion.Get(Ar) < FSkeletalMeshCustomVersion.Type.SplitModelAndRenderData)
        {
            LODModels = Ar.Game switch
            {
                GAME_GameForPeace => GFPSerializeLODModels(Ar),
                _ => Ar.ReadArray(() => new FStaticLODModel(Ar, bHasVertexColors)),
            };
        }
        else // this part is actually FSkeletalMeshRenderData::Serialize
        {
            if (!stripDataFlags.IsEditorDataStripped())
            {
                bool bIsEditorDataStripped = false;
                if (FFortniteMainBranchObjectVersion.Get(Ar) >= FFortniteMainBranchObjectVersion.Type.AllowSkeletalMeshToReduceTheBaseLOD)
                {
                    var _stripflags = new FStripDataFlags(Ar);
                    bIsEditorDataStripped = _stripflags.IsEditorDataStripped();
                }
                LODModels = Ar.ReadArray(() => new FStaticLODModel(Ar, bHasVertexColors));

                if (FSkeletalMeshCustomVersion.Get(Ar) < FSkeletalMeshCustomVersion.Type.SplitModelAndRenderData)
                {
                    //GenerateGUIDFromHash(Owner);
                }
                else
                {
                    var SkeletalMeshModelGUID = Ar.Read<FGuid>();
                    var bGuidIsHash = Ar.ReadBoolean();
                }

                if (!bIsEditorDataStripped)
                {
                    if (FFortniteMainBranchObjectVersion.Get(Ar) >= FFortniteMainBranchObjectVersion.Type.AllowSkeletalMeshToReduceTheBaseLOD
                        && FUE5MainStreamObjectVersion.Get(Ar) < FUE5MainStreamObjectVersion.Type.ConvertReductionBaseSkeletalMeshBulkDataToInlineReductionCacheData)
                    {
                        // actually it should be FReductionBaseSkeletalMeshBulkData, but it's serialized as bulk data
                        var OriginalReductionSourceMeshData_DEPRECATED = Ar.ReadArray(() => new FByteBulkData(Ar));
                    }

                    if (FUE5MainStreamObjectVersion.Get(Ar) >= FUE5MainStreamObjectVersion.Type.ConvertReductionBaseSkeletalMeshBulkDataToInlineReductionCacheData)
                    {
                        Ar.SkipArray<FInlineReductionCacheData>(); //InlineReductionCacheDatas
                    }
                }
            }

            var bCooked = Ar.ReadBoolean();
            if (Ar.Versions["SkeletalMesh.KeepMobileMinLODSettingOnDesktop"])
            {
                var minMobileLODIdx = Ar.Read<int>();
            }

            if (Ar.Game is GAME_GearsofWarEDay)
            {
                Ar.SkipBulkArrayData();
                Ar.SkipArray<uint>();
                var count = Ar.Read<int>();
                for (var i = 0; i < count; i++)
                {
                    Ar.Position += 8;
                    Ar.SkipArray<uint>();
                    Ar.Position += 4;
                }
                Ar.Position += 32;
            }

            if (bCooked && LODModels == null)
            {
                var useNewCookedFormat = Ar.Versions["SkeletalMesh.UseNewCookedFormat"];
                LODModels = new FStaticLODModel[Ar.Read<int>()];
                for (var i = 0; i < LODModels.Length; i++)
                {
                    LODModels[i] = new FStaticLODModel();
                    if (useNewCookedFormat)
                    {
                        LODModels[i].SerializeRenderItem(Ar, bHasVertexColors, NumVertexColorChannels);
                    }
                    else
                    {
                        LODModels[i].SerializeRenderItem_Legacy(Ar, bHasVertexColors, NumVertexColorChannels);
                    }
                }

                if (Ar.Game == GAME_Stalker2)
                {
                    var fallbackLODModels = new FStaticLODModel[Ar.Read<int>()];
                    for (var i = 0; i < fallbackLODModels.Length; i++)
                    {
                        fallbackLODModels[i] = new FStaticLODModel();
                        fallbackLODModels[i].SerializeRenderItem(Ar, bHasVertexColors, NumVertexColorChannels);
                    }

                    LODModels = [.. LODModels, .. fallbackLODModels];
                }

                switch (Ar.Game)
                {
                    case GAME_GangstarMirageCity:
                        foreach (var lod in LODModels)
                        {
                            if (lod.AdditionalBuffer is not FPositionVertexBuffer positions || lod.VertexBufferGPUSkin?.VertsFloat == null)
                                continue;

                            positions.ApplyBounds(ImportedBounds);
                            for (var i = 0; i < lod.VertexBufferGPUSkin.VertsFloat.Length; i++)
                            {
                                lod.VertexBufferGPUSkin.VertsFloat[i].Pos = positions.Verts[i];
                            }
                        }
                        break;
                    case GAME_RocoKingdomWorld:
                        foreach (var lod in LODModels)
                        {
                            if (lod.VertexBufferGPUSkin?.VertsFloat == null)
                                continue;

                            for (var i = 0; i < lod.VertexBufferGPUSkin.VertsFloat.Length; i++)
                            {
                                var vert = lod.VertexBufferGPUSkin.VertsFloat[i];
                                vert.Pos = ImportedBounds.BoxExtent * vert.Pos + ImportedBounds.Origin;
                            }
                        }
                        break;
                }
                if (Ar.Game is GAME_DeadzoneRogue2) Ar.Position += 4;

                if (Ar.Game >= GAME_UE5_5 || Ar.Game is GAME_SilverPalace)
                {
                    NaniteResources = new FNaniteResources(Ar);
                }

                if (Ar.Game is GAME_DeadzoneRogue) Ar.Position += 4;

                if (useNewCookedFormat)
                {
                    var numInlinedLODs = Ar.Read<byte>();
                    var numNonOptionalLODs = Ar.Read<byte>();
                }
            }
        }

        if (Ar.Game == GAME_WorldofJadeDynasty)
        {
            _ = new FStripDataFlags(Ar);
            for (var i = 0; i < LODModels?.Length; i++)
            {
                if (Ar.ReadBoolean() && GetOrDefault<bool>("bGenerateMeshDistanceField")) _ = new FDistanceFieldVolumeData5(Ar);
            }
        }

        if (Ar.Game is GAME_GearsofWarEDay && Ar.ReadBoolean())
        {
            Ar.Position += 16;
            Ar.SkipMultipleFixedArrays(Ar.Read<int>(), 3);
            Ar.SkipMultipleFixedArrays(Ar.Read<int>(), 32);
        }

        if (Ar.Ver >= EUnrealEngineObjectUE3Version.ADD_SKELMESH_NAMEINDEXMAP && Ar.Ver < EUnrealEngineObjectUE4Version.REFERENCE_SKELETON_REFACTOR)
        {
            var length = Ar.Read<int>();
            Ar.Position += 12 * length; // TMap<FName, int32> DummyNameIndexMap
        }

        if (Ar.Ver >= EUnrealEngineObjectUE3Version.SKELMESH_BONE_KDOP && Ar.Game < GAME_UE4_0)
        {
            // this is not an array of ints, it's a complex FPerPolyBoneCollisionData struct
            Ar.SkipArray<int>(); // PerPolyBoneKDOPs
        }

        if (Ar.Ver >= EUnrealEngineObjectUE3Version.ADDED_EXTRA_SKELMESH_VERTEX_INFLUENCE_MAPPING && Ar.Game < GAME_UE4_0)
        {
            Ar.SkipArray(Ar.SkipFString); // BoneBreakNames
            if (Ar.Ver >= EUnrealEngineObjectUE3Version.ADDED_EXTRA_SKELMESH_VERTEX_INFLUENCE_CUSTOM_MAPPING)
            {
                Ar.SkipArray<int>(); // BoneBreakOptions
            }
        }

        if (Ar.Ver >= EUnrealEngineObjectUE3Version.APEX_CLOTHING && Ar.Game < GAME_UE4_0)
        {
            var ApexClothingAssets = Ar.Read<int>();
            for (var i = 0; i < ApexClothingAssets; i++)
            {
                var bAssetValid = Ar.ReadBoolean();

                if (bAssetValid)
                {
                    Ar.SkipArray<byte>(); // NameBuffer
                    Ar.SkipArray<byte>(); // Buffer
                }
            }
        }

        switch (Ar.Game)
        {
            case GAME_Back4Blood:
                Ar.Position += 8;
                break;
            case >= GAME_UE4_0:
                if (Ar.Game is GAME_MonsterHunterOutlanders) Ar.Position += 8;
                _ = Ar.ReadArray(() => new FPackageIndex(Ar)); // dummyObjs
                break;
        }

        if (Ar.Ver >= EUnrealEngineObjectUE3Version.DYNAMICTEXTUREINSTANCES && FRenderingObjectVersion.Get(Ar) < FRenderingObjectVersion.Type.TextureStreamingMeshUVChannelData)
        {
            Ar.SkipFixedArray(sizeof(float));
        }

        if ((Ar.Game >= GAME_UE4_19 && !Ar.IsFilterEditorOnly) || Ar.Game < GAME_UE4_19)
        {
            if (Ar.Ver >= EUnrealEngineObjectUE4Version.APEX_CLOTH)
            {
                if (FSkeletalMeshCustomVersion.Get(Ar) < FSkeletalMeshCustomVersion.Type.NewClothingSystemAdded)
                {
                    var num = GetOrDefault("ClothingAssets", Array.Empty<StructProperty>()).Length;
                    Ar.SkipMultipleFixedArrays(num, 1);
                }
            }
        }

        if (Ar.Ver >= EUnrealEngineObjectUE3Version.SKELETAL_MESH_SIMPLIFICATION && Ar.Game < GAME_UE4_0)
        {
            var bHaveSourceData = Ar.ReadBoolean();
            if (bHaveSourceData)
            {
                _ = new FStaticLODModel(Ar, bHasVertexColors);
            }
        }

        if (Ar.Game >= GAME_UE4_0 && bEnablePerPolyCollision)
        {
            _ = new FPackageIndex(Ar); // BodySetup 
        }

        if (Ar.Game == GAME_OutlastTrials) Ar.Position += 1;
        if (Ar.Game == GAME_WeHappyFew) Ar.Position += 20;

        if (TryGetValue(out FStructFallback[] lodInfos, "LODInfo") || TryGetValue(out lodInfos, "SourceModels"))
        {
            for (var i = 0; i < LODModels?.Length; i++)
            {
                var lodInfo = i < lodInfos.Length ? lodInfos[i] : null;
                if (lodInfo is null || !lodInfo.TryGetValue(out int[] lodMatMap, "LODMaterialMap")) continue;

                var lodModel = LODModels[i];
                for (var j = 0; j < lodModel.Sections.Length; j++)
                {
                    if (j < lodMatMap.Length && lodMatMap[j] >= 0 && lodMatMap[j] < SkeletalMaterials.Length)
                    {
                        lodModel.Sections[j].MaterialIndex = (short) Math.Clamp((ushort) lodMatMap[j], 0, SkeletalMaterials.Length);
                    }
                }
            }
        }
    }

    public sealed override void PopulateMorphTargetVerticesData()
    {
        if (LODModels is null || MorphTargets.Length == 0) return;

        if (Owner?.Provider?.Versions.Game is GAME_MortalKombat1)
        {
            PopulateMorphTargetVerticesDataMK1();
            return;
        }

        var maxLodLevel = -1;
        for (int i = 0; i < LODModels.Length; i++)
        {
            if (LODModels[i].MorphTargetVertexInfoBuffers is not null)
            {
                maxLodLevel = i + 1;
            }
        }

        if (maxLodLevel == -1) return;

        for (int index = 0; index < MorphTargets.Length; index++)
        {
            if (!MorphTargets[index].TryLoad<UMorphTarget>(out var morphTarget))
                continue;

            var morphLODModels = morphTarget.MorphLODModels;
            if (morphLODModels.Length == 0)
            {
                var morphTargetLODModels = new FMorphTargetLODModel[maxLodLevel];
                for (var i = 0; i < maxLodLevel; i++)
                {
                    if (LODModels[i].MorphTargetVertexInfoBuffers is null || LODModels[i].MorphTargetVertexInfoBuffers!.BatchesPerMorph[index] == 0)
                        morphTargetLODModels[i] = new FMorphTargetLODModel();

                    morphTargetLODModels[i] = new FMorphTargetLODModel(LODModels[i].MorphTargetVertexInfoBuffers!, index, []);
                }

                morphTarget.MorphLODModels = morphTargetLODModels;
                continue;
            }

            for (int j = 0; j < morphLODModels.Length; j++)
            {
                if (morphTarget.TryGetCompressedLODModel(j, out var compressedLodModel))
                {
                    morphLODModels[j] = new FMorphTargetLODModel(morphLODModels[j].SectionIndices, compressedLodModel.PackedDeltaHeaders, compressedLodModel.PackedDeltaData, compressedLodModel.PositionPrecision, compressedLodModel.TangentPrecision);
                }
                else
                {
                    if (morphLODModels[j].Vertices.Length > 0 || morphLODModels[j].NumBaseMeshVerts == 0 || morphLODModels[j].SectionIndices.Length == 0 || j >= LODModels.Length || LODModels[j].MorphTargetVertexInfoBuffers is null) continue;
                    morphLODModels[j] = new FMorphTargetLODModel(LODModels[j].MorphTargetVertexInfoBuffers!, index, morphLODModels[j].SectionIndices);
                }
            }

            if (morphLODModels.Length >= maxLodLevel) continue;

            var newMorphLods = new FMorphTargetLODModel[maxLodLevel];
            Array.Copy(morphLODModels, newMorphLods, morphLODModels.Length);
            for (int j = morphLODModels.Length; j < maxLodLevel; j++)
            {
                if (j < LODModels.Length && LODModels[j].MorphTargetVertexInfoBuffers is not null)
                    newMorphLods[j] = new FMorphTargetLODModel(LODModels[j].MorphTargetVertexInfoBuffers!, index, []);
                else
                    newMorphLods[j] = new FMorphTargetLODModel();
            }

            morphTarget.MorphLODModels = newMorphLods;
        }
    }

    protected internal override void WriteJson(JsonWriter writer, JsonSerializer serializer)
    {
        base.WriteJson(writer, serializer);

        writer.WritePropertyName(nameof(ImportedBounds));
        serializer.Serialize(writer, ImportedBounds);

        writer.WritePropertyName(nameof(SkeletalMaterials));
        serializer.Serialize(writer, SkeletalMaterials);

        writer.WritePropertyName(nameof(LODModels));
        serializer.Serialize(writer, LODModels);

        writer.WritePropertyName(nameof(NaniteResources));
        serializer.Serialize(writer, NaniteResources);
    }

    /// <summary>
    /// Locates the cooked render stream that follows an undecodable property region by scanning for the
    /// reference skeleton. A candidate is accepted only when the bone array is self-consistent: every
    /// parent index points backwards (parent[i] &lt; i, bone 0 the only root), names resolve in the package
    /// name map, and the pose array carries the same count - which is what makes the scan self-checking rather than
    /// pattern-guessing.
    /// </summary>
    private static long? FindArkRenderStream(FAssetArchive Ar, long start, long validPos)
    {
        var nameCount = Ar.NameMap?.Length ?? int.MaxValue;
        var end = Math.Min(validPos - 2048, start + 0x100000);
        // byte steps: unversioned property data is packed, so the stream need not be 4-aligned
        for (var pos = start; pos <= end; pos++)
        {
            try
            {
                var probe = (FAssetArchive)Ar.Clone();
                probe.Position = pos;
                var numBones = probe.Read<int>();
                if (numBones is < 2 or > 4000)
                    continue;
                var bonesStart = probe.Position;
                var valid = true;
                for (var b = 0; b < numBones; b++)
                {
                    probe.Position = bonesStart + (long)b * 12;
                    var nameIndex = probe.Read<int>();   // FMeshBoneInfo = FName(index+number) + ParentIndex
                    var number = probe.Read<int>();
                    var parentIndex = probe.Read<int>();
                    // FName number is the "_N" suffix (Tail_1 = "Tail" #2), so any value >= 0 is legal;
                    // exactly one root (bone 0, parent -1), every other parent earlier in the array
                    if (number < 0 || nameIndex < 0 || nameIndex >= nameCount ||
                        (b == 0 ? parentIndex != -1 : parentIndex < 0 || parentIndex >= b))
                    {
                        valid = false;
                        break;
                    }
                }
                if (!valid)
                    continue;
                probe.Position = bonesStart + (long)numBones * 12;
                if (probe.Read<int>() != numBones)
                    continue;
                return pos;
            }
            catch (Exception e) when (e is ParserException or EndOfStreamException or ArgumentException) { }
        }
        return null;
    }

    /// <summary>
    /// Whether the archive currently sits on an LOD preamble (strip flags + two bool ints + array count).
    /// </summary>
    private static bool IsUsableArkLodPreamble(FAssetArchive Ar)
    {
        try
        {
            var probe = (FAssetArchive)Ar.Clone();
            probe.Position += 2; // FStripDataFlags
            if (probe.Read<int>() is not (0 or 1)) // bIsLODCookedOut
                return false;
            if (probe.Read<int>() is not (0 or 1)) // bInlined
                return false;
            return probe.Read<int>() is >= 0 and <= 4000; // RequiredBones count
        }
        catch (Exception e) when (e is ParserException or EndOfStreamException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Finds the next LOD preamble after an inline LOD's trailing metadata. Accepted candidates must have
    /// valid preamble bools and a RequiredBones array that is sorted ascending, which real bone-requirement
    /// lists always are (UE sorts them) and arbitrary metadata bytes are not.
    /// </summary>
    private static long? FindArkNextLod(FAssetArchive Ar, long start, long validPos)
    {
        var end = Math.Min(validPos - 16, start + 8192);
        for (var pos = start; pos <= end; pos++)
        {
            try
            {
                var probe = (FAssetArchive)Ar.Clone();
                probe.Position = pos + 2; // FStripDataFlags
                if (probe.Read<int>() is not (0 or 1) || probe.Read<int>() is not (0 or 1))
                    continue;
                var numRequired = probe.Read<int>();
                if (numRequired is < 10 or > 4000)
                    continue;
                var valid = true;
                var previous = -1;
                for (var i = 0; i < numRequired; i++)
                {
                    var boneIndex = probe.Read<ushort>();
                    if (boneIndex <= previous)
                    {
                        valid = false;
                        break;
                    }
                    previous = boneIndex;
                }
                if (valid)
                    return pos;
            }
            catch (Exception e) when (e is ParserException or EndOfStreamException or ArgumentException) { }
        }
        return null;
    }

    /// <summary>
    /// ASA recovery path for when the property region could not be deserialized: parses the manual stream
    /// (reference skeleton + cooked LOD models) that was located behind it. ASA writes the strip flags,
    /// bounds and material array through the property (record) stream, so those are recovered separately:
    /// materials by scanning the property region, bounds from the LOD0 vertex positions.
    /// </summary>
    private void DeserializeArkRenderData(FAssetArchive Ar, long propsStart, long renderStreamPos, long validPos)
    {
        Ar.Position = renderStreamPos;
        ReferenceSkeleton = new FReferenceSkeleton(Ar);
        if (!Ar.ReadBoolean()) // bCooked
            throw new ParserException(Ar, "ASA mesh recovery expected cooked LOD models");

        // bHasVertexColors was skipped with the property region, and the cooked vertex payload only
        // deserializes cleanly when the color-buffer assumption matches what was baked in. Read once
        // assuming no colors; if the stream desyncs, rewind and read with colors.
        var numLODs = Ar.Read<int>();
        var lodRegionStart = Ar.Position;
        for (var attempt = 0;; attempt++)
        {
            try
            {
                Ar.Position = lodRegionStart;
                LODModels = new FStaticLODModel[numLODs];
                for (var i = 0; i < numLODs; i++)
                {
                    // Inline LODs are followed by per-buffer availability + ray-tracing metadata that
                    // the base class only consumes for the bulk path, so the position after an inline
                    // LOD is not the next LOD's preamble; re-anchor it before reading.
                    if (i > 0 && !IsUsableArkLodPreamble(Ar))
                    {
                        if (FindArkNextLod(Ar, Ar.Position, validPos) is not long nextPreamble)
                            throw new ParserException(Ar, "ASA mesh recovery could not locate the next LOD model");
                        Ar.Position = nextPreamble;
                    }
                    LODModels[i] = new FStaticLODModel();
                    LODModels[i].SerializeRenderItem(Ar, attempt > 0, NumVertexColorChannels);
                }
                bHasVertexColors = attempt > 0;
                break;
            }
            catch (ParserException) when (attempt == 0) { }
        }

        SkeletalMaterials = FindArkMaterials(Ar, propsStart, renderStreamPos);
        Materials = new FPackageIndex?[SkeletalMaterials.Length];
        for (var i = 0; i < Materials.Length; i++)
            Materials[i] = SkeletalMaterials[i].MaterialInterface;

        // Screen sizes live in the skipped LODInfo property; the exporters only index it per LOD.
        LODInfo = new FSkeletalMeshLODGroupSettings[numLODs];
        for (var i = 0; i < numLODs; i++)
            LODInfo[i] = new FSkeletalMeshLODGroupSettings(new FStructFallback());

        ImportedBounds = ComputeRecoveredBounds();
        Bounds = ImportedBounds;

        // The remaining property-backed fields keep the same defaults the normal path falls back to.
        NumVertexColorChannels = 0;
        MorphTargets = Array.Empty<FPackageIndex>();
        Sockets = Array.Empty<FPackageIndex>();
        bEnablePerPolyCollision = false;
        PhysicsAsset = new FPackageIndex();
        AssetUserData = Array.Empty<FPackageIndex>();
        // The Skeleton reference lives in the unreadable property region; leaving it null is correct -
        // a guessed index would make exporters load the wrong object. Bone data comes from
        // ReferenceSkeleton, which was recovered from the render stream.
        Skeleton = new FPackageIndex();
    }

    /// <summary>
    /// Recovers the material slot array from the property region: each slot serializes as an object pointer
    /// followed by its slot FName, so candidates are [negative index][valid name index][number 0] whose
    /// index resolves to an object whose class name contains "Material". Region order is array order.
    /// </summary>
    private static FSkeletalMaterial[] FindArkMaterials(FAssetArchive Ar, long start, long end)
    {
        var nameMap = Ar.NameMap;
        if (nameMap is null)
            return [];
        // The array itself: int32 count, then count 44-byte FSkeletalMaterial records
        // ({import index, slot FName (any number: Bison "lambert5_ncl_1"), UV channel data, ...}).
        // Every record's import must resolve, to a material class or to an import whose class
        // is not resolvable (zen imports: ShoulderDragon_Winter's body and eye). The longest such
        // array wins; the per-record scan below is only the fallback when no array is found.
        if (FindArkMaterialArray(Ar, start, end) is { Length: > 0 } array)
            return array;
        var materials = new List<FSkeletalMaterial>();
        for (var pos = start; pos + 12 <= end; pos++)
        {
            int index, nameIndex, number;
            try
            {
                var probe = (FAssetArchive)Ar.Clone();
                probe.Position = pos;
                index = probe.Read<int>();
                nameIndex = probe.Read<int>();
                number = probe.Read<int>();
            }
            catch (Exception e) when (e is ParserException or EndOfStreamException)
            {
                break;
            }
            if (index >= 0 || number != 0 || nameIndex < 0 || nameIndex >= nameMap.Length)
                continue;
            if (Ar.Owner?.ResolvePackageIndex(new FPackageIndex(Ar, index)) is not { } resolved ||
                resolved.Class?.Name.Text.Contains("Material", StringComparison.OrdinalIgnoreCase) != true)
                continue;
            materials.Add(new FSkeletalMaterial(new FPackageIndex(Ar, index))
            {
                MaterialSlotName = new FName(nameMap[nameIndex], nameIndex, 0),
            });
        }
        return [.. materials];
    }

    private static FSkeletalMaterial[]? FindArkMaterialArray(FAssetArchive Ar, long start, long end)
    {
        const int record = 44;
        var nameMap = Ar.NameMap!;
        FSkeletalMaterial[]? best = null;
        for (var pos = start; pos + 4 + record <= end; pos++)
        {
            int count;
            var probe = (FAssetArchive)Ar.Clone();
            try { probe.Position = pos; count = probe.Read<int>(); }
            catch (Exception e) when (e is ParserException or EndOfStreamException) { break; }
            if (count < 1 || count > 64 || pos + 4 + (long)count * record > end || (best != null && count <= best.Length))
                continue;
            var slots = new List<FSkeletalMaterial>();
            for (var k = 0; k < count; k++)
            {
                int index, nameIndex, number;
                try
                {
                    probe.Position = pos + 4 + (long)k * record;
                    index = probe.Read<int>();
                    nameIndex = probe.Read<int>();
                    number = probe.Read<int>();
                }
                catch (Exception e) when (e is ParserException or EndOfStreamException) { break; }
                if (index >= 0 || index < -4096 || nameIndex < 0 || nameIndex >= nameMap.Length || number < 0 || number > 1000)
                    break;
                var resolved = Ar.Owner?.ResolvePackageIndex(new FPackageIndex(Ar, index));
                if (resolved is null)
                    break;
                var cls = resolved.Class?.Name.Text;
                if (cls != null && !cls.Contains("Material", StringComparison.OrdinalIgnoreCase))
                    break;
                slots.Add(new FSkeletalMaterial(new FPackageIndex(Ar, index))
                {
                    MaterialSlotName = new FName(nameMap[nameIndex], nameIndex, number),
                });
            }
            if (slots.Count == count)
                best = [.. slots];
        }
        return best;
    }

    private FBoxSphereBounds ComputeRecoveredBounds()
    {
        if (LODModels.Length == 0)
            return new FBoxSphereBounds();
        var buffer = LODModels[0].VertexBufferGPUSkin;
        if (buffer.GetVertexCount() == 0)
            return new FBoxSphereBounds();

        var min = new FVector(double.MaxValue, double.MaxValue, double.MaxValue);
        var max = new FVector(double.MinValue, double.MinValue, double.MinValue);
        var count = 0;
        void Accumulate(FVector p)
        {
            count++;
            min = new FVector(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
            max = new FVector(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
        }
        // Cooked skeletal meshes always land in VertsFloat/VertsHalf (the exporter reads only these;
        // the packed variants are a legacy path with quantized positions).
        foreach (var v in buffer.VertsFloat) Accumulate(v.Pos);
        foreach (var v in buffer.VertsHalf) Accumulate(v.Pos);
        if (count == 0)
            return new FBoxSphereBounds();

        var origin = (min + max) * 0.5f;
        var extent = (max - min) * 0.5f;
        return new FBoxSphereBounds(origin, extent, extent.Size());
    }
}
