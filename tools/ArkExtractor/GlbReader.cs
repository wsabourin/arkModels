using System.Text.Json;

namespace ArkExtractor;

/// <summary>
/// Minimal GLB (binary glTF) reader — enough to pull a skin's joint node names
/// and inverse bind matrices out of an already-exported base mesh GLB, so the
/// animation-only GLBs we generate share the exact same bind space.
/// </summary>
public sealed class GlbSkin
{
    public required string[] JointNames { get; init; }
    /// <summary>One 16-float column-major matrix per joint, as stored in the source GLB.</summary>
    public required float[][] InverseBindMatrices { get; init; }
    public required HashSet<string> NodeNames { get; init; }
    /// <summary>Joints that carry a non-zero skin weight on at least one vertex of any primitive.</summary>
    public required HashSet<string> WeightedJoints { get; init; }
}

public static class GlbReader
{
    public static GlbSkin ReadFirstSkin(string glbPath)
    {
        var bytes = File.ReadAllBytes(glbPath);
        if (bytes.Length < 20 || BitConverter.ToUInt32(bytes, 0) != 0x46546C67)
            throw new InvalidDataException($"{glbPath} is not a GLB file");

        var offset = 12; // header: magic, version, length
        string? json = null;
        byte[]? bin = null;

        while (offset + 8 <= bytes.Length)
        {
            var chunkLen = (int)BitConverter.ToUInt32(bytes, offset);
            var chunkType = BitConverter.ToUInt32(bytes, offset + 4);
            var chunkData = new ArraySegment<byte>(bytes, offset + 8, chunkLen);
            if (chunkType == 0x4E4F534A) json = System.Text.Encoding.UTF8.GetString(chunkData);
            else if (chunkType == 0x004E4942) bin = chunkData.ToArray();
            offset += 8 + chunkLen;
        }

        if (json is null) throw new InvalidDataException("GLB has no JSON chunk");
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var nodeNames = new HashSet<string>(StringComparer.Ordinal);
        if (root.TryGetProperty("nodes", out var nodes))
            foreach (var n in nodes.EnumerateArray())
                if (n.TryGetProperty("name", out var nm))
                    nodeNames.Add(nm.GetString()!);

        if (!root.TryGetProperty("skins", out var skins) || skins.GetArrayLength() == 0)
            throw new InvalidDataException("GLB contains no skin");
        var skin = skins[0];

        var joints = skin.GetProperty("joints");
        var jointNames = new string[joints.GetArrayLength()];
        var i = 0;
        foreach (var j in joints.EnumerateArray())
        {
            var nodeIdx = j.GetInt32();
            jointNames[i++] = nodes[nodeIdx].TryGetProperty("name", out var nm)
                ? nm.GetString() ?? $"node_{nodeIdx}"
                : $"node_{nodeIdx}";
        }

        var mats = new float[jointNames.Length][];
        if (skin.TryGetProperty("inverseBindMatrices", out var ibm) && bin is not null)
        {
            var acc = root.GetProperty("accessors")[ibm.GetInt32()];
            var bv = root.GetProperty("bufferViews")[acc.GetProperty("bufferView").GetInt32()];
            var basePos = bv.TryGetProperty("byteOffset", out var bo) ? bo.GetInt32() : 0;
            var byteOffset = basePos + (acc.TryGetProperty("byteOffset", out var ao) ? ao.GetInt32() : 0);
            var count = acc.GetProperty("count").GetInt32();
            if (count != jointNames.Length)
                throw new InvalidDataException($"IBM accessor count {count} != joints {jointNames.Length}");

            for (var m = 0; m < count; m++)
            {
                var matslice = new float[16];
                for (var f = 0; f < 16; f++)
                    matslice[f] = BitConverter.ToSingle(bin, byteOffset + (m * 16 + f) * 4);
                mats[m] = matslice;
            }
        }
        else
        {
            for (var m = 0; m < mats.Length; m++) mats[m] = Identity();
        }

        var weighted = new HashSet<string>(StringComparer.Ordinal);
        if (bin is not null && root.TryGetProperty("meshes", out var meshes))
            foreach (var mesh in meshes.EnumerateArray())
            foreach (var prim in mesh.GetProperty("primitives").EnumerateArray())
            foreach (var attr in prim.GetProperty("attributes").EnumerateObject())
            {
                if (!attr.Name.StartsWith("JOINTS_")) continue;
                var wName = "WEIGHTS_" + attr.Name[7..];
                if (!prim.GetProperty("attributes").TryGetProperty(wName, out var wIdx)) continue;
                var js = ReadVec4(root, bin, attr.Value.GetInt32());
                var ws = ReadVec4(root, bin, wIdx.GetInt32());
                for (var v = 0; v < js.Length; v++)
                    if (ws[v] > 0 && js[v] < jointNames.Length) weighted.Add(jointNames[(int)js[v]]);
            }

        return new GlbSkin { JointNames = jointNames, InverseBindMatrices = mats, NodeNames = nodeNames, WeightedJoints = weighted };
    }

    /// <summary>A VEC4 accessor flattened to floats (byte/short/float components, byteStride honoured; normalised integers are not rescaled, which only matters for "> 0" tests).</summary>
    private static float[] ReadVec4(JsonElement root, byte[] bin, int accessor)
    {
        var acc = root.GetProperty("accessors")[accessor];
        var bv = root.GetProperty("bufferViews")[acc.GetProperty("bufferView").GetInt32()];
        var start = (bv.TryGetProperty("byteOffset", out var bo) ? bo.GetInt32() : 0)
                    + (acc.TryGetProperty("byteOffset", out var ao) ? ao.GetInt32() : 0);
        var ct = acc.GetProperty("componentType").GetInt32();
        var size = ct switch { 5121 => 1, 5123 => 2, 5126 => 4, _ => throw new InvalidDataException($"skin attribute component type {ct}") };
        var stride = bv.TryGetProperty("byteStride", out var st) ? st.GetInt32() : 4 * size;
        var count = acc.GetProperty("count").GetInt32();
        var outv = new float[count * 4];
        for (var i = 0; i < count; i++)
        for (var c = 0; c < 4; c++)
        {
            var o = start + i * stride + c * size;
            outv[i * 4 + c] = ct switch { 5121 => bin[o], 5123 => BitConverter.ToUInt16(bin, o), _ => BitConverter.ToSingle(bin, o) };
        }
        return outv;
    }

    public static float[] Identity()
    {
        var m = new float[16];
        m[0] = m[5] = m[10] = m[15] = 1f;
        return m;
    }
}
