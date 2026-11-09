using CUE4Parse.FileProvider;
using CUE4Parse.UE4.AssetRegistry;

namespace ArkExtractor;

/// <summary>
/// The game's asset registry (ShooterGame/AssetRegistry.bin): every cooked asset with its class
/// and tags. A creature is a blueprint whose native C++ parent is PrimalDinoCharacter: the
/// game's own definition, independent of folder (Dragontopia keeps its dragons under
/// Dragons/, not Dinos/) and of file name (Pteroteuthis_Char_BP, Lamprey_Character).
/// docs/PLAN-registry.md.
/// </summary>
public sealed class Registry
{
    public const string RegistryPath = "ShooterGame/AssetRegistry.bin";
    private const string DinoNativeParent = ".PrimalDinoCharacter'";

    /// <summary>A creature blueprint: package path (ShooterGame/Content/...) and its parent blueprint, if any.</summary>
    public sealed record CreatureBp(string Path, string? Parent);

    /// <summary>Creature blueprints by package path (case-insensitive), only those present in the paks.</summary>
    public IReadOnlyDictionary<string, CreatureBp> Creatures { get; }

    private Registry(Dictionary<string, CreatureBp> creatures) => Creatures = creatures;

    private static readonly object Gate = new();
    private static Registry? _cached;

    /// <summary>Loads the registry once per process. Unreadable, or no creature blueprints: an error, never an empty list.</summary>
    public static Registry Load(DefaultFileProvider provider)
    {
        lock (Gate)
        {
            if (_cached != null) return _cached;
            if (!provider.Files.ContainsKey(RegistryPath))
                throw new InvalidDataException($"{RegistryPath} not found in the game files; creature discovery needs it");
            var state = new FAssetRegistryState(provider.CreateReader(RegistryPath));
            var creatures = new Dictionary<string, CreatureBp>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in state.PreallocatedAssetDataBuffers)
            {
                // the Blueprint asset carries the class tags (its generated class repeats them)
                if (a.AssetClass.Text != "Blueprint") continue;
                string? native = null, parent = null;
                foreach (var kv in a.TagsAndValues)
                {
                    if (kv.Key.Text == "NativeParentClass") native = kv.Value;
                    else if (kv.Key.Text == "ParentClass") parent = kv.Value;
                }
                if (native == null || !native.EndsWith(DinoNativeParent, StringComparison.Ordinal)) continue;
                var path = Discovery.FromGamePath(a.PackageName.Text);
                if (!provider.Files.ContainsKey($"{path}.uasset")) continue; // registered but not shipped
                creatures[path] = new CreatureBp(path, ParentPackage(parent));
            }
            if (creatures.Count == 0)
                throw new InvalidDataException($"{RegistryPath}: no blueprint derives from PrimalDinoCharacter; the registry was not read correctly");
            return _cached = new Registry(creatures);
        }
    }

    /// <summary>
    /// "BlueprintGeneratedClass'/Game/X/Y.Y_C'" -> "ShooterGame/Content/X/Y"; a native parent
    /// ("/Script/...") has no blueprint package and gives null.
    /// </summary>
    private static string? ParentPackage(string? tag)
    {
        if (tag == null) return null;
        var q = tag.IndexOf('\'');
        var objectPath = q >= 0 ? tag[(q + 1)..].TrimEnd('\'') : tag;
        if (!objectPath.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase)) return null;
        var dot = objectPath.IndexOf('.');
        return Discovery.FromGamePath(dot >= 0 ? objectPath[..dot] : objectPath);
    }
}
