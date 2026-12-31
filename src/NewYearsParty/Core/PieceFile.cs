using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace NewYearsParty.Core;

public enum MeshKind
{
    /// <summary>Drawn like the game's furniture.</summary>
    Solid,

    /// <summary>A picture with holes in it, such as cut paper.</summary>
    Cut,

    /// <summary>See-through, such as glass.</summary>
    Clear,
}

/// <summary>One mesh of a model. A mesh that <paramref name="Moves"/> turns around the model's pivot.</summary>
public sealed record PieceMesh(MeshKind Kind, bool Moves, float[] Positions, sbyte[] Normals, float[] Uvs, int[] Triangles)
{
    public int VertexCount => Positions.Length / 3;
}

/// <summary>
/// A model file: a line of JSON that says what follows, then the meshes, then the pictures. The whole file is gzipped.
/// Sizes are in metres. Wall pieces face -z with their back at 0, and everything else stands on or hangs from y 0.
/// </summary>
public sealed class PieceFile
{
    private const string Mover = "Mover";

    private PieceFile(IReadOnlyList<PieceMesh> meshes, IReadOnlyDictionary<string, byte[]> pictures, (float X, float Y, float Z) pivot)
    {
        Meshes = meshes;
        Pictures = pictures;
        Pivot = pivot;
    }

    public IReadOnlyList<PieceMesh> Meshes { get; }

    /// <summary>The pictures by name: color, surface and, on pieces that shine, glow.</summary>
    public IReadOnlyDictionary<string, byte[]> Pictures { get; }

    public (float X, float Y, float Z) Pivot { get; }

    public int TriangleCount => Meshes.Sum(mesh => mesh.Triangles.Length / 3);

    public static PieceFile Read(byte[] file)
    {
        using var packed = new GZipStream(new MemoryStream(file), CompressionMode.Decompress);
        using var open = new MemoryStream();

        packed.CopyTo(open);

        var bytes = open.ToArray();
        var line = Array.IndexOf(bytes, (byte)'\n');

        if (line < 0) throw new InvalidDataException("the model file has no first line");

        using var head = JsonDocument.Parse(bytes.AsMemory(0, line));
        var at = (line + 4) / 4 * 4;

        T[] Take<T>(int count) where T : struct
        {
            var size = count * Marshal.SizeOf<T>();
            var part = MemoryMarshal.Cast<byte, T>(bytes.AsSpan(at, size)).ToArray();

            at += size;

            return part;
        }

        var meshes = new List<PieceMesh>();

        foreach (var mesh in head.RootElement.GetProperty("meshes").EnumerateArray())
        {
            var kind = mesh.GetProperty("kind").GetString()!;
            var moves = kind.StartsWith(Mover, StringComparison.Ordinal);
            var vertices = mesh.GetProperty("v").GetInt32();
            var positions = Take<float>(vertices * 3);
            var packedNormals = Take<sbyte>(vertices * 4);
            var uvs = Take<float>(vertices * 2);
            var triangles = Take<int>(mesh.GetProperty("i").GetInt32());

            meshes.Add(new PieceMesh(Enum.Parse<MeshKind>(moves ? kind[Mover.Length..] : kind), moves, positions, packedNormals, uvs, triangles));
        }

        var pictures = new Dictionary<string, byte[]>();

        foreach (var picture in head.RootElement.GetProperty("pictures").EnumerateArray())
            pictures[picture[0].GetString()!] = Take<byte>(picture[1].GetInt32());

        if (at != bytes.Length) throw new InvalidDataException($"the model file has {bytes.Length - at} bytes too many");

        var pivot = head.RootElement.TryGetProperty("pivot", out var point) && point.ValueKind == JsonValueKind.Array
            ? (point[0].GetSingle(), point[1].GetSingle(), point[2].GetSingle())
            : (0f, 0f, 0f);

        return new PieceFile(meshes, pictures, pivot);
    }

    /// <summary>The lowest and highest corner of the whole model.</summary>
    public ((float X, float Y, float Z) Min, (float X, float Y, float Z) Max) Bounds()
    {
        var min = new[] { float.MaxValue, float.MaxValue, float.MaxValue };
        var max = new[] { float.MinValue, float.MinValue, float.MinValue };

        foreach (var mesh in Meshes)
        {
            var shift = mesh.Moves ? new[] { Pivot.X, Pivot.Y, Pivot.Z } : new float[3];

            for (var i = 0; i < mesh.Positions.Length; i++)
            {
                var value = mesh.Positions[i] + shift[i % 3];

                min[i % 3] = Math.Min(min[i % 3], value);
                max[i % 3] = Math.Max(max[i % 3], value);
            }
        }

        return ((min[0], min[1], min[2]), (max[0], max[1], max[2]));
    }
}
