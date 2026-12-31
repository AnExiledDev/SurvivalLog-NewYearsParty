using System;
using System.Collections.Generic;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>Finds the first wall, floor or piece of furniture in the way of a ray.</summary>
public delegate bool FindSurface(Vector3 from, Vector3 way, float reach, out Vector3 at, out Vector3 facing);

/// <summary>
/// The spots of light a mirror ball throws round the room. Each mirror sends one ray out from the middle of the ball,
/// and its spot is laid flat on whatever the ray meets, stretched the way real light would be.
/// </summary>
public sealed class BallLight
{
    /// <summary>How far out from the middle a ray starts, clear of the ball itself.</summary>
    public const float Start = 0.42f;

    private const float Reach = 9f;
    private const float Turn = 0.3f;
    private const float Gap = 0.012f;
    private const float FlattestAngle = 0.16f;
    private const int BeamCount = 26;

    private static readonly string[][] Colors =
    {
        new[] { "ff4fa0", "39c8ff", "ffc24a", "9a6bff", "fff4e0" },
        new[] { "ffffff", "fff3df", "eaf3ff", "ffffff", "fff8ec" },
        new[] { "ffc45a", "ffdf9c", "ff9d3c", "ffd27a", "fff0cc" },
        new[] { "6fc4ff", "c9ecff", "4a86ff", "9fe6ff", "f2fbff" },
    };

    private readonly List<Spot> _spots = new();
    private readonly List<Beam> _beams = new();
    private readonly Vector3[] _hues;

    public BallLight(int style)
    {
        var random = new Random(8);

        _hues = Array.ConvertAll(Colors[Math.Clamp(style, 0, Colors.Length - 1)], Fire.Rgb);

        // Small sharp spots, and a few big soft ones that turn the other way.
        AddLayer(random, rows: 13, keep: 0.72f, size: 0.3f, speed: 1f, bright: 1.15f);
        AddLayer(random, rows: 7, keep: 0.5f, size: 0.42f, speed: -0.6f, bright: 0.2f);

        for (var i = 0; i < BeamCount; i++)
        {
            var rise = -0.95f + random.NextSingle() * 1.35f;
            var angle = (i + random.NextSingle() * 0.6f) / BeamCount * MathF.Tau * 3f;

            _beams.Add(new Beam(Way(rise, angle), 1.1f + random.NextSingle() * 0.7f, _hues[i % _hues.Length]));
        }
    }

    public int Spots => _spots.Count;

    /// <summary>The color of the glow on the room, which drifts through the ball's colors.</summary>
    public Vector3 Glow(float seconds)
    {
        var at = seconds * 0.25f;
        var from = (int)MathF.Floor(at) % _hues.Length;

        return Vector3.Lerp(_hues[from], _hues[(from + 1) % _hues.Length], Fire.Ease(at - MathF.Floor(at), 0.2f, 0.8f));
    }

    /// <summary>Lays every spot that lands on a surface the viewer can see the front of.</summary>
    /// <param name="ball">The middle of the ball. The places found are measured from here.</param>
    public void AddSpots(FireShape shape, FindSurface find, Vector3 ball, Vector3 eye, float seconds, float bright)
    {
        foreach (var spot in _spots)
        {
            var way = Spun(spot.Way, seconds * Turn * spot.Speed);

            if (!find(ball + way * Start, way, Reach, out var at, out var facing)) continue;

            var straight = -Vector3.Dot(way, facing);

            // The room's near walls are cut away, and only their backs face the viewer.
            if (straight < FlattestAngle || Vector3.Dot(eye - at, facing) <= 0f) continue;

            var far = Vector3.Distance(at, ball);
            var across = Vector3.Normalize(Vector3.Cross(MathF.Abs(way.Y) > 0.98f ? Vector3.UnitX : Vector3.UnitY, way));
            var up = Vector3.Cross(way, across);
            var (sin, cos) = MathF.SinCos(spot.Tilt);
            var size = spot.Size * far;
            var power = bright * spot.Bright * MathF.Min(1f, straight * 1.6f + 0.06f) / (0.7f + 0.12f * far * far);

            shape.AddCard(at - ball + facing * Gap, Laid((across * cos + up * sin) * size, way, facing), Laid((up * cos - across * sin) * size, way, facing), FireShape.Pack(_hues[spot.Hue] * power, 1f), 0f, 1f);
        }
    }

    public void AddBeams(FireShape shape, in Eye eye, float radius, float seconds, float bright)
    {
        foreach (var beam in _beams)
        {
            var way = Spun(beam.Way, seconds * Turn);

            shape.AddBeam(way * radius, way * (radius + beam.Length), 0.012f, 0.055f, beam.Color * bright, eye);
        }
    }

    /// <summary>Slides an edge along the ray until it lies on the surface.</summary>
    private static Vector3 Laid(Vector3 edge, Vector3 way, Vector3 facing) => edge - way * (Vector3.Dot(edge, facing) / Vector3.Dot(way, facing));

    private void AddLayer(Random random, int rows, float keep, float size, float speed, float bright)
    {
        for (var row = 0; row < rows; row++)
        {
            var rise = ((row + 0.5f) / rows - 0.5f) * MathF.PI;
            var columns = Math.Max(3, (int)(rows * 2 * MathF.Cos(rise)));

            for (var column = 0; column < columns; column++)
            {
                if (random.NextSingle() > keep) continue;

                var angle = (column + 0.5f + (random.NextSingle() - 0.5f) * 0.5f) / columns * MathF.Tau;
                var share = random.NextSingle();
                var hue = share < 0.2f ? 0 : share < 0.4f ? 1 : share < 0.6f ? 2 : share < 0.78f ? 3 : 4;

                _spots.Add(new Spot(Way(rise + (random.NextSingle() - 0.5f) * 0.4f * MathF.PI / rows, angle), size * (0.65f + 0.35f * random.NextSingle()) * MathF.PI / rows, (random.NextSingle() - 0.5f) * 0.9f, hue, bright * (0.45f + 0.55f * random.NextSingle()), speed));
            }
        }
    }

    private static Vector3 Way(float rise, float angle) => new(MathF.Cos(rise) * MathF.Cos(angle), MathF.Sin(rise), MathF.Cos(rise) * MathF.Sin(angle));

    private static Vector3 Spun(Vector3 way, float angle)
    {
        var (sin, cos) = MathF.SinCos(angle);

        return new Vector3(way.X * cos - way.Z * sin, way.Y, way.X * sin + way.Z * cos);
    }

    private readonly record struct Spot(Vector3 Way, float Size, float Tilt, int Hue, float Bright, float Speed);

    private readonly record struct Beam(Vector3 Way, float Length, Vector3 Color);
}
