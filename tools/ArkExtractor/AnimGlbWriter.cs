using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArkExtractor;

/// <summary>
/// Writes animation-only GLB files: the full bone hierarchy (identical node
/// names and rest transforms to the base mesh GLB), a skin that reuses the
/// base GLB's inverse bind matrices, a 3-vertex degenerate skinned primitive
/// (so importers instantiate a real armature), and one glTF animation per clip
/// with dense per-frame TRS channels.
/// </summary>
public sealed class AnimGlbWriter
{
    private readonly string _armatureName;
    private readonly BoneNode[] _bones;
    private readonly GlbSkin _baseSkin;

    public AnimGlbWriter(string armatureName, BoneNode[] bones, GlbSkin baseSkin)
    {
        _armatureName = armatureName;
        _bones = bones;
        _baseSkin = baseSkin;
    }

    /// <summary>Rest transform of one bone, already converted to glTF space.</summary>
    public sealed record BoneNode(string Name, int ParentIndex, float[] Translation, float[] Rotation, float[] Scale);

    /// <summary>Pre-converted (glTF space) channel data for one clip.</summary>
    public sealed class ClipData(string name, float[] times)
    {
        public string Name { get; } = name;
        public float[] Times { get; } = times;
        public List<BoneChannel> Channels { get; } = [];
    }

    public sealed class BoneChannel(string boneName)
    {
        public string BoneName { get; } = boneName;
        public float[][]? Translation { get; set; }  // [frame][3]
        public float[][]? Rotation { get; set; }     // [frame][4]
        public float[][]? Scale { get; set; }        // [frame][4], only when non-unit
    }

    private readonly List<byte[]> _views = [];
    private readonly List<Accessor> _accessors = [];

    private sealed class Accessor
    {
        public int BufferView;
        public string Type = "";
        public int ComponentType = 5126; // FLOAT
        public int Count;
        public float[]? Min;
        public float[]? Max;
    }

    public void Write(string glbPath, IReadOnlyList<ClipData> clips)
    {
        // ---- bone nodes (parent index is always < child index in a UE reference skeleton)
        var nodeEntries = new List<Dictionary<string, object>>(_bones.Length + 2);
        var boneNodeIndex = new int[_bones.Length];
        var childrenOf = new List<int>[_bones.Length];
        for (var i = 0; i < _bones.Length; i++)
        {
            boneNodeIndex[i] = nodeEntries.Count;
            childrenOf[i] = [];
            nodeEntries.Add(new Dictionary<string, object>
            {
                ["name"] = _bones[i].Name,
                ["translation"] = _bones[i].Translation,
                ["rotation"] = _bones[i].Rotation,
                ["scale"] = _bones[i].Scale,
            });
        }
        var roots = new List<int>();
        for (var i = 0; i < _bones.Length; i++)
        {
            var p = _bones[i].ParentIndex;
            if (p >= 0 && p < _bones.Length) childrenOf[p].Add(i);
            else roots.Add(i);
        }
        for (var i = 0; i < _bones.Length; i++)
            if (childrenOf[i].Count > 0)
                nodeEntries[i]["children"] = childrenOf[i].Select(c => boneNodeIndex[c]).ToList();

        // wrapper node mirrors the base GLB's armature node name
        var wrapperIdx = nodeEntries.Count;
        nodeEntries.Add(new Dictionary<string, object>
        {
            ["name"] = _armatureName,
            ["children"] = roots.Select(r => boneNodeIndex[r]).ToList(),
        });

        // ---- skin: joints + IBM copied from the base mesh GLB by node name
        var byName = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < _bones.Length; i++) byName[_bones[i].Name] = boneNodeIndex[i];

        var jointNames = _baseSkin.JointNames;
        var joints = new List<int>(jointNames.Length);
        var ibm = new float[jointNames.Length][];
        for (var j = 0; j < jointNames.Length; j++)
        {
            if (!byName.TryGetValue(jointNames[j], out var nodeIdx))
                throw new InvalidDataException($"Base skin joint '{jointNames[j]}' is not in the skeleton — regenerate the base GLB.");
            joints.Add(nodeIdx);
            ibm[j] = _baseSkin.InverseBindMatrices[j];
        }

        // ---- degenerate 3-vertex primitive keeps the file tiny while forcing
        //      glTF importers to build a skinned armature rather than empties
        var ibmAcc = AddMat4Accessor(ibm);
        var posAcc = AddVec3Accessor([[0, 0, 0], [0, 0, 0], [0, 0, 0]], withBounds: true);
        var idxAcc = AddScalarAccessorU16([0, 1, 2]);
        var jointsAcc = AddUByte4Accessor(new byte[12]);
        var weightsAcc = AddUByte4Accessor([255, 0, 0, 0, 255, 0, 0, 0, 255, 0, 0, 0]);

        var meshNodeIdx = nodeEntries.Count;
        nodeEntries.Add(new Dictionary<string, object> { ["name"] = "degenerate", ["mesh"] = 0, ["skin"] = 0 });

        // ---- animations
        var animations = new List<object>(clips.Count);
        foreach (var clip in clips)
        {
            var timeAcc = AddTimeAccessor(clip.Times);
            var channels = new List<object>();
            var samplers = new List<object>();

            foreach (var ch in clip.Channels)
            {
                if (!byName.TryGetValue(ch.BoneName, out var node)) continue;

                if (ch.Translation is { Length: > 0 })
                {
                    samplers.Add(new { input = timeAcc, output = AddVec3Accessor(ch.Translation), interpolation = "LINEAR" });
                    channels.Add(new { sampler = samplers.Count - 1, target = new { node, path = "translation" } });
                }
                if (ch.Rotation is { Length: > 0 })
                {
                    samplers.Add(new { input = timeAcc, output = AddVec4Accessor(ch.Rotation), interpolation = "LINEAR" });
                    channels.Add(new { sampler = samplers.Count - 1, target = new { node, path = "rotation" } });
                }
                if (ch.Scale is { Length: > 0 })
                {
                    samplers.Add(new { input = timeAcc, output = AddVec4Accessor(ch.Scale), interpolation = "LINEAR" });
                    channels.Add(new { sampler = samplers.Count - 1, target = new { node, path = "scale" } });
                }
            }

            animations.Add(new { name = clip.Name, channels, samplers });
        }

        // ---- document
        var bufferBytes = _views.Sum(v => (v.Length + 3) & ~3);
        var viewOffsets = new int[_views.Count];
        for (var i = 1; i < _views.Count; i++)
            viewOffsets[i] = viewOffsets[i - 1] + ((_views[i - 1].Length + 3) & ~3);

        var doc = new Dictionary<string, object>
        {
            ["asset"] = new { version = "2.0", generator = "ArkExtractor" },
            ["scene"] = 0,
            ["scenes"] = new[] { new { nodes = new[] { wrapperIdx, meshNodeIdx } } },
            ["nodes"] = nodeEntries,
            ["meshes"] = new[]
            {
                new
                {
                    primitives = new[]
                    {
                        new
                        {
                            attributes = new { POSITION = posAcc, JOINTS_0 = jointsAcc, WEIGHTS_0 = weightsAcc },
                            indices = idxAcc,
                            mode = 4,
                        }
                    }
                }
            },
            ["skins"] = new[]
            {
                new { name = "skinned_skeleton", joints, inverseBindMatrices = ibmAcc, skeleton = roots.Count > 0 ? boneNodeIndex[roots[0]] : wrapperIdx }
            },
            ["animations"] = animations,
            ["accessors"] = _accessors.Select(a => (object)new
            {
                bufferView = a.BufferView,
                componentType = a.ComponentType,
                count = a.Count,
                type = a.Type,
                min = a.Min,
                max = a.Max,
            }),
            ["bufferViews"] = _views.Select((v, i) => (object)new
            {
                buffer = 0,
                byteOffset = viewOffsets[i],
                byteLength = v.Length,
            }),
            ["buffers"] = new[] { new { byteLength = bufferBytes } },
        };

        var json = JsonSerializer.SerializeToUtf8Bytes(doc, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        });
        var jsonPad = (4 - json.Length % 4) % 4;
        var binPad = (4 - bufferBytes % 4) % 4;
        var totalLen = 12 + 8 + json.Length + jsonPad + 8 + bufferBytes + binPad;

        using var fs = File.Create(glbPath);
        Span<byte> header = stackalloc byte[12];
        WriteU32(header, 0x46546C67); WriteU32(header[4..], 2); WriteU32(header[8..], (uint)totalLen);
        fs.Write(header);
        WriteU32(header[..4], (uint)(json.Length + jsonPad)); WriteU32(header[4..8], 0x4E4F534A);
        fs.Write(header[..8]); fs.Write(json); if (jsonPad > 0) fs.Write(new byte[jsonPad]);
        WriteU32(header[..4], (uint)(bufferBytes + binPad)); WriteU32(header[4..8], 0x004E4942);
        fs.Write(header[..8]);
        foreach (var v in _views)
        {
            fs.Write(v);
            var pad = (4 - v.Length % 4) % 4;
            if (pad > 0) fs.Write(stackalloc byte[pad]);
        }
        if (binPad > 0) fs.Write(new byte[binPad]);
    }

    private static void WriteU32(Span<byte> dst, uint v) => BinaryPrimitives.WriteUInt32LittleEndian(dst, v);

    // ---- accessor helpers; each accessor gets its own (naturally aligned) buffer view

    private int AddAccessor(Accessor a, byte[] data)
    {
        _accessors.Add(a);
        _views.Add(data);
        return _accessors.Count - 1;
    }

    private int AddTimeAccessor(float[] times)
    {
        var data = new byte[times.Length * 4];
        for (var i = 0; i < times.Length; i++) BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(i * 4), times[i]);
        return AddAccessor(new Accessor
        {
            Type = "SCALAR",
            Count = times.Length,
            Min = [times.Min()],
            Max = [times.Max()],
        }, data);
    }

    private int AddVec3Accessor(float[][] rows, bool withBounds = false)
    {
        var data = new byte[rows.Length * 12];
        float[] mn = [float.MaxValue, float.MaxValue, float.MaxValue];
        float[] mx = [float.MinValue, float.MinValue, float.MinValue];
        for (var i = 0; i < rows.Length; i++)
            for (var c = 0; c < 3; c++)
            {
                var v = rows[i][c];
                BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(i * 12 + c * 4), v);
                if (v < mn[c]) mn[c] = v;
                if (v > mx[c]) mx[c] = v;
            }
        return AddAccessor(new Accessor { Type = "VEC3", Count = rows.Length, Min = withBounds ? mn : null, Max = withBounds ? mx : null }, data);
    }

    private int AddVec4Accessor(float[][] rows)
    {
        var data = new byte[rows.Length * 16];
        for (var i = 0; i < rows.Length; i++)
            for (var c = 0; c < 4; c++)
                BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(i * 16 + c * 4), rows[i][c]);
        return AddAccessor(new Accessor { Type = "VEC4", Count = rows.Length }, data);
    }

    private int AddMat4Accessor(float[][] mats)
    {
        var data = new byte[mats.Length * 64];
        for (var i = 0; i < mats.Length; i++)
            for (var c = 0; c < 16; c++)
                BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(i * 64 + c * 4), mats[i][c]);
        return AddAccessor(new Accessor { Type = "MAT4", Count = mats.Length }, data);
    }

    private int AddScalarAccessorU16(ushort[] values)
    {
        var data = new byte[values.Length * 2];
        for (var i = 0; i < values.Length; i++) BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(i * 2), values[i]);
        return AddAccessor(new Accessor { Type = "SCALAR", ComponentType = 5123, Count = values.Length }, data);
    }

    private int AddUByte4Accessor(byte[] flat) =>
        AddAccessor(new Accessor { Type = "VEC4", ComponentType = 5121, Count = flat.Length / 4 }, flat);
}
