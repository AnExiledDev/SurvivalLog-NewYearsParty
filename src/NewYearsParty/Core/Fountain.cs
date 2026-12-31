using System;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>A cone on the floor that sprays gold, changes color, crackles, and ends wide and full of stars.</summary>
public sealed class Fountain : Firework
{
    // The show was drawn at 24 seconds. A shorter or longer one stretches these moments, not the sparks.
    private const float DrawnLength = 24f;

    private static readonly string[][] Hues =
    {
        new[] { "ff9d2e", "ff5f14", "ffc468", "ff8a24", "ffd9a0", "ff8a24" },
        new[] { "dfe9ff", "8fb4ff", "f3f6ff", "dfe9ff", "bcd4ff", "7fa2ff" },
        new[] { "ffb13d", "ff7a1c", "3df0a0", "2aa8ff", "c46bff", "ff5fae" },
        new[] { "ffb13d", "ff6a1c", "ff4a34", "ff9a2a", "ffd98a", "ff3a2a" },
    };

    private static readonly Vector3 Mouth = new(0f, 0.27f, 0f);
    private readonly Vector3[] _colors;
    private readonly float _pace;

    public Fountain(int style, float seconds, int seed) : base(5200, seed)
    {
        Length = seconds;
        _pace = DrawnLength / seconds;
        _colors = Array.ConvertAll(Hues[style], Rgb);
    }

    public override float Length { get; }

    protected override void Burn(float seconds, float step)
    {
        var t = seconds * _pace;
        var up = Fire.Ease(t, 0.5f, 2.4f) * (1f - Fire.Ease(t, 21.6f, 23f));
        var mid = Fire.Ease(t, 7f, 7.6f);
        var end = Fire.Ease(t, 14.4f, 15f);
        var power = up * (0.88f + 0.12f * MathF.Sin(seconds * 21f) * MathF.Sin(seconds * 7.3f));
        var stage = end > 0.5f ? 4 : mid > 0.5f ? 2 : 0;
        var (color, second) = (_colors[stage], _colors[stage + 1]);

        if (t is > 0.1f and < 1f)
            for (var i = Fire.Rate("fuse", 90f, step); i > 0; i--)
                Fire.Add(new Spark(Mouth, Fire.AnyWay() * 0.5f + new Vector3(0f, 0.4f, 0f), Rgb("ff9d2e")) { Life = Fire.Any(0.15f, 0.3f), Trail = 0.03f, Drag = 3f, Wide = 0.002f });

        if (t is > 1f and < 23.6f)
            for (var i = Fire.Rate("smoke", 7f, step, isSpark: false); i > 0; i--)
                Fire.Add(new Puff(new Vector3(0f, t > 22.6f ? 0.3f : Fire.Any(1.1f, 1.8f), 0f), new Vector3(Fire.Around(0.15f), 0.55f, Fire.Around(0.15f)), color) { EndColor = Rgb("55534f"), Size = 0.12f, EndSize = 0.62f, Life = 2.6f, Thick = 0.1f, Cool = 2.4f });

        if (up <= 0.01f) return;

        Hiss = power;

        for (var i = Fire.Rate("jet", 170f * up, step); i > 0; i--)
            Fire.Add(new Spark(Mouth, Spray(0.07f, 3.4f, 5.6f, power), Rgb("fff0cf")) { EndColor = color, Turn = 0.4f, Life = Fire.Any(0.16f, 0.38f), Trail = 0.05f, Drag = 1.4f, Wide = 0.0075f, Power = 1.7f });

        for (var i = Fire.Rate("main", (520f + 260f * end) * up, step); i > 0; i--)
        {
            var speed = Spray(0.2f + 0.14f * end, 4.2f, 6.7f + 0.3f * end, power);
            var life = Fire.Any(0.75f, 1.5f);
            var born = Fire.Add(new Spark(Mouth, speed, color)
            {
                EndColor = second, Turn = 0.55f, Life = life, Trail = Fire.Any(0.09f, 0.16f), Drag = 1.05f, Fall = 6.4f,
                Wide = Fire.Any(0.0034f, 0.0058f), Power = 1.5f, Twinkle = Fire.Any() < 0.25f ? 0.8f : 0f,
            });

            if (mid > 0.5f && Fire.Any() < 0.09f + end * 0.05f) Crackle(Fire.Where(Mouth, speed, 1.05f, 6.4f, life * 0.8f), born + life * 0.8f, color, second);
        }

        if (end > 0.5f)
            for (var i = Fire.Rate("stars", 46f * up, step); i > 0; i--)
                Fire.Add(new Spark(Mouth, Spray(0.34f, 4.4f, 6.2f, power), _colors[2]) { EndColor = second, Turn = 0.5f, Life = Fire.Any(1.1f, 1.6f), Trail = 0.03f, Drag = 0.9f, Fall = 5.4f, Wide = 0.0105f, Power = 2.2f });

        for (var i = Fire.Rate("glow", 30f, step, isSpark: false); i > 0; i--)
        {
            Fire.Flash(Mouth, color, 0.34f * up, 0.1f, 0.5f * power);
            Fire.Flash(new Vector3(0f, 0.75f, 0f), color, 1.05f * up, 0.12f, 0.11f * power);
        }

        Fire.Shine(color, 2.2f * power, new Vector3(0f, 0.95f, -0.25f));
    }

    private void Crackle(Vector3 at, float due, Vector3 color, Vector3 second)
    {
        if (at.Y < 0.05f) return;

        Fire.Later(due, born =>
        {
            Heard(Bang.Crackle, at, 0.5f);
            Fire.Flash(at, color, 0.05f, 0.12f, 1.3f);

            for (var i = 0; i < 7; i++)
                Fire.Add(new Spark(at, Fire.AnyWay() * Fire.Any(0.9f, 1.6f), Rgb("fff4dd")) { Born = born, EndColor = second, Turn = 0.4f, Life = Fire.Any(0.14f, 0.34f), Trail = 0.035f, Drag = 5f, Fall = 3f, Wide = 0.0026f, Power = 1.8f });
        });
    }

    private Vector3 Spray(float lean, float slow, float fast, float power)
    {
        var (sin, cos) = MathF.SinCos(Fire.Any() * MathF.Tau);
        var (out_, up) = MathF.SinCos(MathF.Pow(Fire.Any(), 0.7f) * lean);

        return new Vector3(out_ * cos, up, out_ * sin) * Fire.Any(slow, fast) * (0.35f + 0.65f * power);
    }
}
