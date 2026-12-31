using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>Sparklers that burn along their wires: three in a jar, a heart, a star or the year.</summary>
public sealed class Sparklers : Firework
{
    private const float LightUp = 0.6f;

    private static readonly Vector3 White = Fire.Rgb("fff0cf");
    private static readonly Vector3 Hot = Fire.Rgb("fff6e2");
    private static readonly Vector3 Gold = Fire.Rgb("ffb13d");
    private static readonly Vector3 Ember = Fire.Rgb("ff5a1c");
    private static readonly Vector3 Ash = Fire.Rgb("6a6864");

    private static readonly Dictionary<int, float[]> Digits = new()
    {
        [2] = new[] { -.05f, .05f, -.035f, .085f, 0f, .1f, .04f, .085f, .05f, .045f, .03f, 0f, -.02f, -.055f, -.05f, -.1f, 0f, -.1f, .055f, -.1f },
        [0] = Enumerable.Range(0, 17).SelectMany(i => new[] { .052f * MathF.Sin(i * MathF.Tau / 16f), .1f * MathF.Cos(i * MathF.Tau / 16f) }).ToArray(),
        [7] = new[] { -.05f, .1f, 0f, .1f, .055f, .1f, .03f, .03f, 0f, -.04f, -.015f, -.1f },
    };

    private readonly Line[] _lines;
    private readonly float _burn;

    /// <param name="style">0 in a jar, 1 heart, 2 star, 3 the year.</param>
    public Sparklers(int style, float seconds, int seed) : base(7000, seed)
    {
        _lines = LinesOf(style);
        _burn = MathF.Max(1f, seconds - LightUp - _lines.Max(line => line.Delay));
        Length = seconds;
    }

    public override float Length { get; }

    /// <summary>The places the wires are lit along, for one style.</summary>
    public static IReadOnlyList<IReadOnlyList<Vector3>> Wires(int style) => LinesOf(style).Select(line => line.Points).ToArray();

    protected override void Burn(float t, float step)
    {
        var lit = 0f;
        var share = _lines.Length > 3 ? 0.7f : 1f;

        for (var i = 0; i < _lines.Length; i++)
        {
            var part = (t - LightUp - _lines[i].Delay) / _burn;

            if (part is <= 0f or >= 1f) continue;

            var hot = MathF.Min(1f, part * 25f) * MathF.Min(1f, (1f - part) * 25f);

            lit += hot;
            Tip(Fire, i.ToString(), _lines[i].At(part), Vector3.Zero, hot, share, step);
        }

        if (lit <= 0f) return;

        Hiss = 0.35f * MathF.Min(1f, lit);
        Fire.Shine(Gold, Fire.Any(1.1f, 1.45f) * MathF.Min(1f, lit), new Vector3(0f, 0.42f, -0.12f));
    }

    /// <summary>The sparks of one burning tip, which may be on the move.</summary>
    public static void Tip(Fire fire, string key, Vector3 at, Vector3 speed, float hot, float share, float step)
    {
        for (var i = fire.Rate("s" + key, 330f * hot * share, step); i > 0; i--)
        {
            var way = fire.AnyWay() * fire.Any(1.1f, 3.2f) + speed;
            var life = fire.Any(0.13f, 0.34f);
            var born = fire.Add(new Spark(at, way, White) { EndColor = Gold, Turn = 0.35f, Life = life, Trail = 0.055f, Drag = 4.4f, Fall = 1.6f, Wide = 0.0021f, Power = 1.7f });

            if (fire.Any() >= 0.42f) continue;

            var split = Fire.Where(at, way, 4.4f, 1.6f, life * 0.85f);

            fire.Later(born + life * 0.85f, due =>
            {
                for (var j = 0; j < 5; j++)
                    fire.Add(new Spark(split, fire.AnyWay() * fire.Any(0.55f, 1.3f) + way * 0.08f, Hot) { Born = due, EndColor = Gold, Turn = 0.5f, Life = fire.Any(0.09f, 0.21f), Trail = 0.045f, Drag = 5f, Fall = 1.5f, Wide = 0.0016f, Power = 1.9f });
            });
        }

        for (var i = fire.Rate("d" + key, 16f * hot, step); i > 0; i--)
            fire.Add(new Spark(at, new Vector3(fire.Around(0.25f), 0.1f, fire.Around(0.25f)) + speed, Gold) { EndColor = Ember, Turn = 0.4f, Life = fire.Any(0.5f, 0.9f), Trail = 0.05f, Drag = 0.8f, Fall = 4f, Wide = 0.0024f, Power = 1.4f });

        for (var i = fire.Rate("g" + key, 30f, step, isSpark: false); i > 0; i--)
        {
            fire.Flash(at, Hot, 0.04f, 0.07f, 1.1f * hot);
            fire.Flash(at, Gold, 0.2f, 0.1f, 0.1f * hot * share * fire.Any(0.8f, 1.2f));
        }

        for (var i = fire.Rate("m" + key, 3f, step, isSpark: false); i > 0; i--)
            fire.Add(new Puff(at, new Vector3(fire.Around(0.04f), 0.3f, fire.Around(0.04f)), Gold) { EndColor = Ash, Size = 0.02f, EndSize = 0.2f, Life = 2f, Thick = 0.11f, Cool = 3f });
    }

    private static Line[] LinesOf(int style) => style switch
    {
        0 => new[] { Straight(.012f, 0f, .13f, .4f, 0f), Straight(-.014f, .008f, -.17f, .36f, .7f), Straight(0f, -.014f, -.02f, .44f, 1.3f) },
        1 => new[] { 1f, -1f }.Select(side => new Line(Enumerable.Range(0, 40).Select(i => Heart(side * i / 39f * MathF.PI)), 0f)).ToArray(),
        2 => new[] { 1, -1 }.Select(side => new Line(Enumerable.Range(0, 6).Select(i => StarPoint(side * i)), 0f)).ToArray(),
        _ => new[] { 2, 0, 2, 7 }.Select((digit, i) => new Line(Digits[digit].Chunk(2).Select(at => new Vector3((i - 1.5f) * .145f + at[0], .3f + at[1], 0f)), i * .5f)).ToArray(),
    };

    // The wires in the jar burn from the tip down, and the last third is bare.
    private static Line Straight(float x, float z, float tilt, float length, float delay)
    {
        var way = Vector3.Normalize(new Vector3(MathF.Sin(tilt), MathF.Cos(tilt), z * 4f));
        var foot = new Vector3(x, .05f, z);

        // The mock-ups face the other way, so front and back are swapped.
        return new Line(new[] { 1f, .34f }.Select(part => (foot + way * length * part) * new Vector3(1f, 1f, -1f)), delay);
    }

    private static Vector3 Heart(float t) =>
        new(.16f * MathF.Pow(MathF.Sin(t), 3f), .36f + .01f * (13f * MathF.Cos(t) - 5f * MathF.Cos(2f * t) - 2f * MathF.Cos(3f * t) - MathF.Cos(4f * t)), 0f);

    private static Vector3 StarPoint(int i)
    {
        var angle = MathF.PI / 2f + i * MathF.PI / 5f;
        var reach = i % 2 != 0 ? .075f : .18f;

        return new Vector3(MathF.Cos(angle) * reach, .36f + MathF.Sin(angle) * reach, 0f);
    }

    /// <summary>A line of points that burns at an even speed.</summary>
    private sealed class Line
    {
        private readonly float[] _far;

        public Line(IEnumerable<Vector3> points, float delay)
        {
            Points = points.ToArray();
            Delay = delay;
            _far = new float[Points.Length];

            for (var i = 1; i < Points.Length; i++) _far[i] = _far[i - 1] + Vector3.Distance(Points[i - 1], Points[i]);
        }

        public Vector3[] Points { get; }

        public float Delay { get; }

        public Vector3 At(float part)
        {
            var goal = part * _far[^1];
            var i = 1;

            while (i < Points.Length - 1 && _far[i] < goal) i++;

            var piece = _far[i] - _far[i - 1];

            return Vector3.Lerp(Points[i - 1], Points[i], piece > 0f ? Math.Clamp((goal - _far[i - 1]) / piece, 0f, 1f) : 1f);
        }
    }
}
