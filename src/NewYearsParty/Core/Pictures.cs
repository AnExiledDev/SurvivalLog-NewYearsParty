using System;

namespace NewYearsParty.Core;

/// <summary>The small soft pictures the effects are drawn with, as red, green, blue and alpha bytes from the bottom row up.</summary>
public static class Pictures
{
    /// <summary>The glow across a ribbon in the left half and a round flash in the right half.</summary>
    public static byte[] Spark(int size) => Draw(size, (u, v) =>
    {
        float light;

        if (u < FireShape.RibbonEnd)
        {
            var across = MathF.Abs(u * 4f - 1f);

            light = 0.9f * MathF.Exp(-42f * across * across) + 0.09f * MathF.Exp(-5f * across * across) * (1f - across);
        }
        else
        {
            var far = MathF.Sqrt(Square(u * 4f - 3f) + Square(v * 2f - 1f));

            light = (MathF.Exp(-9f * far * far) + 0.35f * MathF.Exp(-3.2f * far * far)) * (1f - Fire.Ease(far, 0.7f, 1f));
        }

        return (light, 1f);
    });

    /// <summary>The spot one small mirror throws: a square with round corners and soft edges.</summary>
    public static byte[] Spot(int size) => Draw(size, (u, v) =>
    {
        var far = MathF.Pow(MathF.Pow(MathF.Abs(u * 2f - 1f), 3.5f) + MathF.Pow(MathF.Abs(v * 2f - 1f), 3.5f), 1f / 3.5f);

        return (1f - Fire.Ease(far, 0.55f, 0.98f), 1f);
    });

    /// <summary>A lumpy white cloud that is clear at its edges.</summary>
    public static byte[] Smoke(int size)
    {
        var random = new Random(5);
        var lumps = new (float X, float Y, float Size, float Thick)[46];

        for (var i = 0; i < lumps.Length; i++)
        {
            var angle = random.NextSingle() * MathF.Tau;
            var far = MathF.Sqrt(random.NextSingle()) * 0.3f;

            lumps[i] = (0.5f + MathF.Cos(angle) * far, 0.5f + MathF.Sin(angle) * far, 0.08f + random.NextSingle() * 0.12f, 0.1f + random.NextSingle() * 0.16f);
        }

        return Draw(size, (u, v) =>
        {
            var clear = 1f;

            foreach (var lump in lumps)
            {
                var far = MathF.Sqrt(Square(u - lump.X) + Square(v - lump.Y)) / lump.Size;

                if (far < 1f) clear *= 1f - lump.Thick * Square(1f - far * far);
            }

            return (1f, 1f - clear);
        });
    }

    private static float Square(float x) => x * x;

    private static byte[] Draw(int size, Func<float, float, (float Light, float Alpha)> at)
    {
        var bytes = new byte[size * size * 4];

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var (light, alpha) = at((x + 0.5f) / size, (y + 0.5f) / size);
                var start = (y * size + x) * 4;

                bytes[start] = bytes[start + 1] = bytes[start + 2] = Byte(light);
                bytes[start + 3] = Byte(alpha);
            }
        }

        return bytes;
    }

    private static byte Byte(float part) => (byte)(Math.Clamp(part, 0f, 1f) * 255f + 0.5f);
}
