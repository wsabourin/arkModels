using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArkExtractor;

/// <summary>
/// Writes animation-only GLB files: the full bone hierarchy (names matching the
/// base mesh GLB, rest transforms from the reconstructed live skeleton), a skin
/// whose joint order matches the base GLB but whose inverse bind matrices are
/// computed from the rest chain here (glTF skinning = jointWorld * IBM, so node
/// TRS and IBMs must be mutually consistent or animated joints deform around
/// wrong pivots), a 3-vertex degenerate skinned primitive (so importers
/// instantiate a real armature), and one glTF animation per clip with dense
/// per-frame TRS channels.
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

    /// <summary>Pre-converted (glTF space) keyframe data for one clip.</summary>
    public sealed class ClipData(string name)
    {
        public string Name { get; } = name;
        public List<BoneSampler> Samplers { get; } = [];
    }

    /// <summary>
    /// One animation sampler; path is translation/rotation/scale, values are
    /// 3- or 4-component rows matching the path. Times arrays are cached by
    /// reference, so passing one shared uniform grid to many channels produces
    /// a single shared input accessor.
    /// </summary>
    public sealed record BoneSampler(string BoneName, string Path, float[] Times, float[][] Values);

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

        // ---- skin: joints follow the base GLB's joint order so vertex joint
        //      indices stay meaningful; bind matrices are the inverse of the
        //      rest chain built from this file's own node TRS
        var byName = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < _bones.Length; i++) byName[_bones[i].Name] = boneNodeIndex[i];

        var worldRest = new float[_bones.Length][];
        for (var i = 0; i < _bones.Length; i++)
        {
            var local = TrsMat(_bones[i].Translation, _bones[i].Rotation, _bones[i].Scale);
            var p = _bones[i].ParentIndex;
            worldRest[i] = p >= 0 && p < _bones.Length ? Mul4(worldRest[p], local) : local;
        }

        var jointNames = _baseSkin.JointNames;
        var joints = new List<int>(jointNames.Length);
        var ibm = new float[jointNames.Length][];
        for (var j = 0; j < jointNames.Length; j++)
        {
            if (!byName.TryGetValue(jointNames[j], out var nodeIdx))
                throw new InvalidDataException($"Base skin joint '{jointNames[j]}' is not in the skeleton — regenerate the base GLB.");
            joints.Add(nodeIdx);
            ibm[j] = Invert4(worldRest[nodeIdx]);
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
            var channels = new List<object>();
            var samplers = new List<object>();
            var timeAccByArray = new Dictionary<float[], int>();

            foreach (var sampler in clip.Samplers)
            {
                if (!byName.TryGetValue(sampler.BoneName, out var node)) continue;
                if (sampler.Values.Length == 0) continue;

                if (!timeAccByArray.TryGetValue(sampler.Times, out var timeAcc))
                {
                    timeAcc = AddTimeAccessor(sampler.Times);
                    timeAccByArray[sampler.Times] = timeAcc;
                }

                var componentCount = sampler.Values[0].Length;
                if (componentCount != 3 && componentCount != 4)
                    throw new InvalidDataException($"Sampler '{sampler.BoneName}.{sampler.Path}' has {componentCount}-component rows");
                if (sampler.Times.Length != sampler.Values.Length)
                    throw new InvalidDataException($"Sampler '{sampler.BoneName}.{sampler.Path}' has {sampler.Times.Length} times for {sampler.Values.Length} values");

                var outputAcc = componentCount == 4 ? AddVec4Accessor(sampler.Values) : AddVec3Accessor(sampler.Values);
                samplers.Add(new { input = timeAcc, output = outputAcc, interpolation = "LINEAR" });
                channels.Add(new { sampler = samplers.Count - 1, target = new { node, path = sampler.Path } });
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
                // skeleton = the identity wrapper: joint world matrices (and thus
                // the chain-derived bind matrices) are relative to it
                new { name = "skinned_skeleton", joints, inverseBindMatrices = ibmAcc, skeleton = wrapperIdx }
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
        fs.Write(header[..8]); fs.Write(json);
        if (jsonPad > 0) fs.Write(new string(' ', jsonPad).Select(c => (byte)c).ToArray()); // spec: JSON chunk is space-padded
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
        a.BufferView = _views.Count;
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

    // ---- 4x4 math on column-major float[16] (glTF MAT4 layout: m[col * 4 + row])

    internal static readonly float[] Identity4 = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1];

    internal static float[] TrsMat(float[] t, float[] r, float[] s)
    {
        var (x, y, z, w) = (r[0], r[1], r[2], r[3]);
        var m = new float[16];
        m[0] = (1 - 2 * (y * y + z * z)) * s[0]; m[1] = 2 * (x * y + z * w) * s[0]; m[2] = 2 * (x * z - y * w) * s[0];
        m[4] = 2 * (x * y - z * w) * s[1]; m[5] = (1 - 2 * (x * x + z * z)) * s[1]; m[6] = 2 * (y * z + x * w) * s[1];
        m[8] = 2 * (x * z + y * w) * s[2]; m[9] = 2 * (y * z - x * w) * s[2]; m[10] = (1 - 2 * (x * x + y * y)) * s[2];
        m[12] = t[0]; m[13] = t[1]; m[14] = t[2]; m[15] = 1;
        return m;
    }

    internal static float[] Mul4(float[] a, float[] b)
    {
        var m = new float[16];
        for (var c = 0; c < 4; c++)
            for (var r = 0; r < 4; r++)
                m[c * 4 + r] = a[r] * b[c * 4] + a[4 + r] * b[c * 4 + 1] + a[8 + r] * b[c * 4 + 2] + a[12 + r] * b[c * 4 + 3];
        return m;
    }

    internal static float[] Invert4(float[] m)
    {
        // standard cofactor inverse (gl-matrix mat4.invert, column-major)
        var a00 = m[0]; var a01 = m[1]; var a02 = m[2]; var a03 = m[3];
        var a10 = m[4]; var a11 = m[5]; var a12 = m[6]; var a13 = m[7];
        var a20 = m[8]; var a21 = m[9]; var a22 = m[10]; var a23 = m[11];
        var a30 = m[12]; var a31 = m[13]; var a32 = m[14]; var a33 = m[15];

        var b00 = a00 * a11 - a01 * a10;
        var b01 = a00 * a12 - a02 * a10;
        var b02 = a00 * a13 - a03 * a10;
        var b03 = a01 * a12 - a02 * a11;
        var b04 = a01 * a13 - a03 * a11;
        var b05 = a02 * a13 - a03 * a12;
        var b06 = a20 * a31 - a21 * a30;
        var b07 = a20 * a32 - a22 * a30;
        var b08 = a20 * a33 - a23 * a30;
        var b09 = a21 * a32 - a22 * a31;
        var b10 = a21 * a33 - a23 * a31;
        var b11 = a22 * a33 - a23 * a32;

        var det = b00 * b11 - b01 * b10 + b02 * b09 + b03 * b08 - b04 * b07 + b05 * b06;
        if (Math.Abs(det) < 1e-12f)
            throw new InvalidDataException("rest chain matrix is not invertible");
        var inv = 1f / det;

        return
        [
            (a11 * b11 - a12 * b10 + a13 * b09) * inv,
            (a02 * b10 - a01 * b11 - a03 * b09) * inv,
            (a31 * b05 - a32 * b04 + a33 * b03) * inv,
            (a22 * b04 - a21 * b05 - a23 * b03) * inv,
            (a12 * b08 - a10 * b11 - a13 * b07) * inv,
            (a00 * b11 - a02 * b08 + a03 * b07) * inv,
            (a32 * b02 - a30 * b05 - a33 * b01) * inv,
            (a20 * b05 - a22 * b02 + a23 * b01) * inv,
            (a10 * b10 - a11 * b08 + a13 * b06) * inv,
            (a01 * b08 - a00 * b10 - a03 * b06) * inv,
            (a30 * b04 - a31 * b02 + a33 * b00) * inv,
            (a21 * b02 - a20 * b04 - a23 * b00) * inv,
            (a11 * b07 - a10 * b09 - a12 * b06) * inv,
            (a00 * b09 - a01 * b07 + a02 * b06) * inv,
            (a31 * b01 - a30 * b03 - a32 * b00) * inv,
            (a20 * b03 - a21 * b01 + a22 * b00) * inv,
        ];
    }

    /// <summary>
    /// Decompose a column-major TRS product (no shear) back into glTF channel
    /// values: translation, unit quaternion [x,y,z,w], scale.
    /// </summary>
    internal static (float[] T, float[] R, float[] S) DecomposeTrs(float[] m)
    {
        var t = new[] { m[12], m[13], m[14] };

        float ColLen(int c) => MathF.Sqrt(m[c * 4] * m[c * 4] + m[c * 4 + 1] * m[c * 4 + 1] + m[c * 4 + 2] * m[c * 4 + 2]);

        var sx = ColLen(0);
        var sy = ColLen(1);
        var sz = ColLen(2);
        if (Det3(m) < 0) sx = -sx; // mirrored basis: keep the determinant honest
        var s = new[] { sx, sy, sz };

        // rXY = row X, col Y
        var r00 = m[0] / sx; var r10 = m[1] / sx; var r20 = m[2] / sx;
        var r01 = m[4] / sy; var r11 = m[5] / sy; var r21 = m[6] / sy;
        var r02 = m[8] / sz; var r12 = m[9] / sz; var r22 = m[10] / sz;

        float[] q;
        var tr = r00 + r11 + r22;
        if (tr > 0)
        {
            var k = MathF.Sqrt(tr + 1f) * 2f; // 4w
            q = [(r21 - r12) / k, (r02 - r20) / k, (r10 - r01) / k, 0.25f * k];
        }
        else if (r00 > r11 && r00 > r22)
        {
            var k = MathF.Sqrt(1f + r00 - r11 - r22) * 2f; // 4x
            q = [0.25f * k, (r01 + r10) / k, (r02 + r20) / k, (r21 - r12) / k];
        }
        else if (r11 > r22)
        {
            var k = MathF.Sqrt(1f + r11 - r00 - r22) * 2f; // 4y
            q = [(r01 + r10) / k, 0.25f * k, (r12 + r21) / k, (r02 - r20) / k];
        }
        else
        {
            var k = MathF.Sqrt(1f + r22 - r00 - r11) * 2f; // 4z
            q = [(r02 + r20) / k, (r12 + r21) / k, 0.25f * k, (r10 - r01) / k];
        }
        var ql = MathF.Sqrt(q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3]);
        q = [q[0] / ql, q[1] / ql, q[2] / ql, q[3] / ql];
        return (t, q, s);
    }

    private static float Det3(float[] m) =>
        m[0] * (m[5] * m[10] - m[9] * m[6]) -
        m[4] * (m[1] * m[10] - m[9] * m[2]) +
        m[8] * (m[1] * m[6] - m[5] * m[2]);
}
