using System;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>Where the fire is seen from, in the piece's own space.</summary>
/// <param name="PixelSize">How wide one pixel is at one metre from the eye.</param>
public readonly record struct Eye(Vector3 At, Vector3 Right, Vector3 Up, float PixelSize);

/// <summary>
/// Draws a fire into plain arrays: a ribbon along each spark's path, and flat pictures for flashes and smoke, all turned
/// to the viewer. A color is packed as the four bytes red, green, blue, alpha.
/// </summary>
public sealed class FireShape
{
    /// <summary>Colors are stored at this share of their brightness, so a bright spark fits in a byte. The material multiplies it back.</summary>
    public const float Headroom = 3f;

    /// <summary>The spark picture is one image: the ribbon's cross section on the left, the flash on the right.</summary>
    public const float RibbonEnd = 0.5f;

    // Spark cores are drawn four times as wide as they are, to leave room for the soft edge.
    private const float EdgeRoom = 4f;
    private const float LeastPixels = 0.75f;
    private const float LongTrail = 0.3f;

    // A mesh with 16 bit indices holds this many corners.
    private const int MaxCorners = 65000;

    public Vector3[] Places = new Vector3[4096];
    public uint[] Colors = new uint[4096];
    public Vector2[] Spots = new Vector2[4096];
    public int[] Triangles = new int[8192];

    public int Corners { get; private set; }

    public int Indices { get; private set; }

    public Vector3 Low { get; private set; }

    public Vector3 High { get; private set; }

    public void Clear()
    {
        Corners = Indices = 0;
        Low = new Vector3(float.MaxValue);
        High = new Vector3(float.MinValue);
    }

    /// <summary>Adds the sparks and flashes, which light up what is behind them.</summary>
    public void AddLights(Fire fire, in Eye eye)
    {
        foreach (ref readonly var spark in fire.Sparks) AddSpark(fire, spark, eye);

        foreach (ref readonly var glow in fire.Glows)
        {
            var part = glow.Life > 0f ? (fire.Now - glow.Born) / glow.Life : 1f;

            if (part is < 0f or >= 1f) continue;

            var bright = glow.Power * 0.4f * (1f - part) * (1f - part);

            AddCard(glow.At, eye.Right * glow.Size, eye.Up * glow.Size, Pack(glow.Color * bright, 1f), RibbonEnd, 1f);
        }
    }

    public void AddSmoke(Fire fire, in Eye eye)
    {
        foreach (ref readonly var puff in fire.Puffs)
        {
            var age = fire.Now - puff.Born;
            var part = puff.Life > 0f ? age / puff.Life : 1f;

            if (part is < 0f or >= 1f) continue;

            var size = puff.Size + (puff.EndSize - puff.Size) * (1f - (1f - part) * (1f - part));
            var thick = puff.Thick * Smooth(0f, 0.12f, part) * MathF.Pow(1f - part, 1.5f);
            var (sin, cos) = MathF.SinCos(puff.Seed * 40f + age * (puff.Seed - 0.5f) * 0.7f);
            var color = Vector3.Lerp(puff.EndColor, puff.Color, MathF.Exp(-age * puff.Cool));

            AddCard(Fire.Where(puff.From, puff.Speed, puff.Drag, puff.Fall, age), (eye.Right * cos + eye.Up * sin) * size, (eye.Up * cos - eye.Right * sin) * size, Pack(color * Headroom, thick), 0f, 1f);
        }
    }

    private void AddSpark(Fire fire, in Spark spark, in Eye eye)
    {
        var age = fire.Now - spark.Born;

        if (spark.Life <= 0f || age <= 0f || age > spark.Life + spark.Trail) return;

        var pieces = spark.Trail > LongTrail ? 9 : 4;
        var length = MathF.Min(spark.Trail, age);

        if (Corners + (pieces + 1) * 2 > MaxCorners) return;

        Room((pieces + 1) * 2, pieces * 6);

        var last = Vector3.Zero;

        for (var i = 0; i <= pieces; i++)
        {
            var back = i / (float)pieces;
            var when = age - back * length;
            var at = fire.PlaceOf(spark, when);
            var next = i < pieces ? fire.PlaceOf(spark, age - (i + 1) / (float)pieces * length) : last;
            var along = i < pieces ? at - next : last;

            last = along;

            var toEye = eye.At - at;
            var distance = MathF.Max(0.01f, toEye.Length());
            var side = Vector3.Cross(along, toEye);
            var reach = side.Length();

            side = reach > 1e-7f ? side / reach : eye.Right;

            var thinnest = LeastPixels * eye.PixelSize * distance;
            var half = MathF.Max(spark.Wide, thinnest) * EdgeRoom * (1f - 0.55f * back);

            if (i == 0 && along.LengthSquared() > 1e-10f) at += Vector3.Normalize(along) * half * 0.5f;

            var bright = when > spark.Life ? 0f : spark.Power * MathF.Pow(1f - back, 1.6f) * Math.Clamp(spark.Wide / thinnest, 0.35f, 1f);
            var color = Pack(ColorAt(spark, when, fire.Now) * bright, 1f);

            Corner(at - side * half, color, new Vector2(0.01f, 0.5f));
            Corner(at + side * half, color, new Vector2(RibbonEnd - 0.01f, 0.5f));

            if (i == pieces) break;

            var first = Corners - 2;

            Triangle(first, first + 1, first + 2);
            Triangle(first + 2, first + 1, first + 3);
        }
    }

    /// <summary>White hot at first, then its own color, its second one, and a dull red before it goes out.</summary>
    public static Vector3 ColorAt(in Spark spark, float age, float now)
    {
        var part = Math.Clamp(age / spark.Life, 0f, 1f);
        var color = Vector3.Lerp(new Vector3(1f, 0.93f, 0.78f), spark.Color, Smooth(0f, 0.16f, part));

        color = Vector3.Lerp(color, spark.EndColor, Smooth(spark.Turn - 0.08f, spark.Turn + 0.08f, part));
        color = Vector3.Lerp(color, spark.EndColor * new Vector3(1f, 0.35f, 0.12f), Smooth(0.75f, 1f, part));

        var bright = 1f - Smooth(0.55f, 1f, part);

        if (spark.Twinkle > 0f)
        {
            var isOn = Noise(MathF.Floor(now * (14f + 10f * spark.Seed)) + spark.Seed * 91f) > 0.52f;

            bright *= 1f + ((isOn ? 2.2f : 0f) - 1f) * spark.Twinkle * Smooth(0.25f, 0.6f, part);
        }

        return color * bright;
    }

    /// <summary>Adds a straight beam that thins out to nothing at its far end.</summary>
    public void AddBeam(Vector3 from, Vector3 to, float narrow, float wide, Vector3 color, in Eye eye)
    {
        const int Pieces = 4;

        if (Corners + (Pieces + 1) * 2 > MaxCorners) return;

        Room((Pieces + 1) * 2, Pieces * 6);

        var side = Vector3.Cross(to - from, eye.At - from);

        // Seen end on, a beam has no side to show.
        if (side.LengthSquared() < 1e-8f) return;

        side = Vector3.Normalize(side);

        for (var i = 0; i <= Pieces; i++)
        {
            var part = i / (float)Pieces;
            var at = Vector3.Lerp(from, to, part);
            var half = side * (narrow + (wide - narrow) * part);
            var packed = Pack(color * MathF.Pow(1f - part, 1.6f), 1f);

            Corner(at - half, packed, new Vector2(0.01f, 0.5f));
            Corner(at + half, packed, new Vector2(RibbonEnd - 0.01f, 0.5f));

            if (i == Pieces) break;

            var first = Corners - 2;

            Triangle(first, first + 1, first + 2);
            Triangle(first + 2, first + 1, first + 3);
        }
    }

    /// <summary>Adds a flat picture with its middle at <paramref name="at"/>. <paramref name="left"/> and <paramref name="end"/> say which part of the picture file it shows.</summary>
    public void AddCard(Vector3 at, Vector3 right, Vector3 up, uint color, float left, float end)
    {
        if (Corners + 4 > MaxCorners) return;

        Room(4, 6);

        var first = Corners;

        Corner(at - right - up, color, new Vector2(left, 0f));
        Corner(at + right - up, color, new Vector2(end, 0f));
        Corner(at - right + up, color, new Vector2(left, 1f));
        Corner(at + right + up, color, new Vector2(end, 1f));
        Triangle(first, first + 2, first + 1);
        Triangle(first + 1, first + 2, first + 3);
    }

    private void Corner(Vector3 at, uint color, Vector2 spot)
    {
        Places[Corners] = at;
        Colors[Corners] = color;
        Spots[Corners++] = spot;
        Low = Vector3.Min(Low, at);
        High = Vector3.Max(High, at);
    }

    private void Triangle(int a, int b, int c)
    {
        Triangles[Indices++] = a;
        Triangles[Indices++] = b;
        Triangles[Indices++] = c;
    }

    private void Room(int corners, int indices)
    {
        if (Corners + corners > Places.Length)
        {
            var size = Places.Length * 2;

            Array.Resize(ref Places, size);
            Array.Resize(ref Colors, size);
            Array.Resize(ref Spots, size);
        }

        if (Indices + indices > Triangles.Length) Array.Resize(ref Triangles, Triangles.Length * 2);
    }

    /// <summary>Packs a color. One that is too bright for a byte keeps its hue.</summary>
    public static uint Pack(Vector3 color, float alpha)
    {
        color = Vector3.Max(color / Headroom, Vector3.Zero);

        var most = MathF.Max(color.X, MathF.Max(color.Y, color.Z));

        if (most > 1f) color /= most;

        static uint Byte(float part) => (uint)(Math.Clamp(part, 0f, 1f) * 255f + 0.5f);

        return Byte(color.X) | Byte(color.Y) << 8 | Byte(color.Z) << 16 | Byte(alpha) << 24;
    }

    private static float Smooth(float from, float to, float t) => Fire.Ease(t, from, to);

    private static float Noise(float n)
    {
        var x = MathF.Sin(n * 12.9898f) * 43758.547f;

        return x - MathF.Floor(x);
    }
}
