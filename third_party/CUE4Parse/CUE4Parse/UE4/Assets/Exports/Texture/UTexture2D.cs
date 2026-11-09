using CUE4Parse.UE4.Assets.Objects;
using CUE4Parse.UE4.Exceptions;
using CUE4Parse.UE4.Assets.Readers;
using CUE4Parse.UE4.Objects.Core.Math;
using CUE4Parse.UE4.Objects.Core.Misc;
using CUE4Parse.UE4.Objects.Engine;
using CUE4Parse.UE4.Objects.UObject;
using CUE4Parse.UE4.Versions;

namespace CUE4Parse.UE4.Assets.Exports.Texture;

public class UTexture2D : UTexture
{

    public FIntPoint ImportedSize { get; private set; }
    public TextureAddress AddressX { get; private set; }
    public TextureAddress AddressY { get; private set; }
    public bool bForcePVRTC4 { get; private set; }
    public FName TextureFileCacheName { get; private set; }

    public override TextureAddress GetTextureAddressX() => AddressX;
    public override TextureAddress GetTextureAddressY() => AddressY;

    public override void Deserialize(FAssetArchive Ar, long validPos)
    {
        if (Ar.Game == GAME_WorldofJadeDynasty) Ar.Position += 12;
        if (Ar.Game != GAME_ARKSurvivalAscended)
        {
            DeserializeTexture2D(Ar, validPos);
            return;
        }

        // ASA: public .usmap mappings predate the engine-fork class changes, so the unversioned
        // property stream can desync silently and the native data after it is then read from the
        // wrong offset. The cooked platform data is self-identifying (a pixel-format FName such as
        // PF_DXT1 followed by the absolute end offset of the block), so locate it directly.
        var propsStart = Ar.Position;
        try
        {
            DeserializeTexture2D(Ar, validPos);
        }
        catch (ParserException) when (FindArkCookedPlatformData(Ar, propsStart, validPos) is var (pos, serializeMips))
        {
            Format = EPixelFormat.PF_Unknown;
            Ar.Position = pos;
            DeserializeCookedPlatformData(Ar, serializeMips);
        }
    }

    private static (long Position, bool SerializeMipData)? FindArkCookedPlatformData(FAssetArchive Ar, long start, long validPos)
    {
        var nameMap = Ar.NameMap;
        if (nameMap is null) return null;
        for (var pos = start + 4; pos + 16 <= validPos; pos++)
        {
            try
            {
                var probe = (FAssetArchive)Ar.Clone();
                probe.Position = pos;
                var nameIndex = probe.Read<int>();
                var number = probe.Read<int>();
                if (number != 0 || nameIndex < 0 || nameIndex >= nameMap.Length) continue;
                var name = nameMap[nameIndex].Name;
                if (!name.StartsWith("PF_", StringComparison.Ordinal) || !Enum.TryParse(name, out EPixelFormat _)) continue;
                var blockStart = probe.AbsolutePosition;
                var skip = probe.Read<long>();
                if (skip <= 0 || blockStart + skip > Ar.AbsolutePosition - Ar.Position + validPos) continue;
                probe.Position = pos - 4; // bSerializeMipData precedes the first pixel format (UE5.3+)
                var flag = probe.Read<int>();
                return (pos, flag != 0);
            }
            catch (Exception e) when (e is ParserException or EndOfStreamException or ArgumentException) { }
        }
        return null;
    }

    private void DeserializeTexture2D(FAssetArchive Ar, long validPos)
    {
        base.Deserialize(Ar, validPos);
        ImportedSize = GetOrDefault<FIntPoint>(nameof(ImportedSize));
        AddressX = GetOrDefault<TextureAddress>(nameof(AddressX));
        AddressY = GetOrDefault<TextureAddress>(nameof(AddressY));
        bForcePVRTC4 = GetOrDefault<bool>(nameof(bForcePVRTC4));
        TextureFileCacheName = GetOrDefault<FName>(nameof(TextureFileCacheName));

        var stripDataFlags = new FStripDataFlags(Ar);
        var bCooked = Ar.Ver >= EUnrealEngineObjectUE4Version.ADD_COOKED_TO_TEXTURE2D && Ar.ReadBoolean();
        if (Ar.Ver < EUnrealEngineObjectUE4Version.TEXTURE_SOURCE_ART_REFACTOR)
        {
            if (Ar.Ver < EUnrealEngineObjectUE3Version.RENDERING_REFACTOR)
            {
                Ar.Position += sizeof(int) * 2; // int - SizeX, SizeY
                Format = (EPixelFormat)Ar.Read<int>();
            }

            var legacyMips = Array.Empty<FTexture2DMipMap>();

            var bHasLegacyMips =  Ar.Game < GAME_UE4_0 || GetOrDefault("bDisableDerivedDataCache_DEPRECATED", false);
            if (bHasLegacyMips)
            {
                legacyMips = Ar.ReadArray(() => TextureFileCacheName.IsNone ? new FTexture2DMipMap(Ar) : new FTexture2DMipMap(Ar, TextureFileCacheName.Text));
            }

            if (Ar.Ver >= EUnrealEngineObjectUE3Version.ADDED_TEXTURE_FILECACHE_GUIDS)
            {
                Ar.Position += sizeof(uint) * 4; // FGuid - TextureFileCacheGuid_DEPRECATED
            }

            if (Ar.Ver >= EUnrealEngineObjectUE3Version.ADDED_CACHED_IPHONE_DATA)
            {
                Ar.ReadArray(() => new FTexture2DMipMap(Ar)); // CachedPVRTCMips
            }

            if (Ar.Ver >= EUnrealEngineObjectUE3Version.VERSION_NUMBER_FIX_FOR_FLASH_TEXTURES)
            {
                Ar.Position += sizeof(int); // int - CachedFlashMipsMaxResolution
                Ar.ReadArray(() => new FTexture2DMipMap(Ar)); // CachedATITCMips
                new FByteBulkData(Ar); // CachedFlashMips
            }

            if (Ar.Ver >= EUnrealEngineObjectUE3Version.ANDROID_ETC_SEPARATED)
            {
                Ar.ReadArray(() => new FTexture2DMipMap(Ar)); // CachedETCMips
            }

            Format = GetOrDefault(nameof(Format), EPixelFormat.PF_Unknown);

            if (bHasLegacyMips && legacyMips.Length > 0)
            {
                PlatformData.Mips = legacyMips;

                /*
                 * Todo: add the extra android stuff needed
                 * Todo: Find a way to allow users to change Platform

                if (false) // if game is ios
                {
                    if (Format == EPixelFormat.PF_DXT1)
                    {
                        Format = bForcePVRTC4 ? EPixelFormat.PF_PVRTC4 : EPixelFormat.PF_PVRTC2;
                    }
                    else if (Format == EPixelFormat.PF_DXT5)
                    {
                        Format = EPixelFormat.PF_PVRTC4;
                    }
                } else if (false) // if game is android
                {
                    if (Format == EPixelFormat.PF_DXT1)
                    {
                        Format = EPixelFormat.PF_ETC1;
                    } else if (Format == EPixelFormat.PF_DXT5)
                    {
                        // unsupported RGBA4
                    }
                }*/

            }
        }

        if (bCooked)
        {
            var bSerializeMipData = true;
            if (Ar.Game >= GAME_UE5_3 || Ar.Game == GAME_TheFirstDescendant)
            {
                // Controls whether FByteBulkData
                bSerializeMipData = Ar.ReadBoolean();
            }

            if (Ar.Position >= validPos) return;

            DeserializeCookedPlatformData(Ar, bSerializeMipData);
        }
    }
}
