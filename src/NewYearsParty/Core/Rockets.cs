using System;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>A box that sends rockets up, each with its own burst high above it.</summary>
public sealed class Rockets : Firework
{
    private const float Climb = 0.95f;
    private const float ClimbDrag = 0.5f;
    private const float ClimbFall = 4f;
    private const float Golden = 2.39996f;

    // The dots of the two words, as pairs of signed bytes: right and up, in hundredths of the word's height.
    private const string YearDots = "sA7gB0IA2RcpEuQW5R3x+EgJzOTK6LrtQOMa9vv7HRTG4/cS8PDp6fIcGB3ZEr3s2eq177sfIeMI404dBxUNDvoQ+QhTDeD16Rg1GLES4PnEG/oMwvw96DkcQPc85MXt7x0bBCEN8uQqD98CrA+o67Hk2A6586gPIBIVFigKQxUS+xQdRhTj7EjyIxwL4+EQFP3wEKvjCPDX9LYdvx5LHbkdSvnw/DYcPRXm4xrsUAcG7iXtt+1aHKTl1vv06MENJgHhDCfjphE+6+viH/sQHu7s8QK6GMoPBOqwHAkaRgW+FjcUVx4W/yYat/4D4/H/ReuzHkoV1gzfDuLj4e9DHtX3GxfB6xvkBRPM7R7ssxWz+r0D1Qng5SAJyQYP4z/vu+ML9Ez/FvHwClEKyeszFEYeWRUi7N8dwOPs6r339utVETMdJP+qGSfr+O8mBAXmyeQ/88PjGQHKFPYXywoeBqrvRe4X5OIeVB0ED9b/KuXWBfoFSxCoFtwZERTyBvoCQvsoB00SrfMU6ycXzA3IAuD9DR3X8Pv/pej7+Bse6B8X9Dwe7uTBEA4R+fMJDqwbsPfA+UoM5uruE7YWwQpEAh4cUR5H9U0DE+4P+D8cxf7x9UblwRPIGOwduOPd5yL8Ruin48IdRONZGToVGBcWH/QZ7Bau5Er97/M98ecW3woq6MzqHuQU5LoASBzVArXjpQ4c+Pn2t/FAFeETvwXvDcwRKusHGBfrJOT4FTMaKgwpFVcTDfaoE9ntHw/h8rv1tfw=";
    private const string LuckDots = "+esEBdgW+vUC/A3oICnq/wchEvvw/CX1APoiJwHs9P7uH+wG9RYE7v0Q6QoA5OTrDAn0ERsa/RQVFgvzJiLoJv0LEt766Cf8JOHmIOXn/iLr3f/b8/Xq+uMkHwXmBhzmGg4k8eIp9/kL3uTaGRgS5+8C/hcA4N/7+d0I3hgVEfHzGfELFd4l+Rz1DCIl5h8BJOwdIhH4C+LnHSTdC/fj3iAZ6x0hCOzs7BHh/uXy+toD3g8XCO4gEQUS6xUd8A3r6vfc9iEi7hjfFdwVItoXCP0EBvwEFQ394xUc6hAhAAT5/hH06g/55e4JARkZ/fwACv0A6CEO7SIIF/0H5e4RCRrtDPAfJuzjHvvj4xwlF+0hFBkR6dod2hwFJP7e+Nfz//Tq8g7fFyEc+ObYDBbrJPrxHOLs7wvmG9/92SEL5PgFCwUO+BUM+h3d//3kA+ro8PkV7+rhEyIj9x7z8w4B9/b25xYW/QMh5ScaC+rl6wMFGPr4IxYY3/siHugA8BIX5eER5CPkGQbw9h7kEeEJCOP1+eLt/xQJBgj5ASTp+CEe4CUl4fkiABLrDeQe7PnuEP36++z09vzjAB3+GiLwGvEA6RseG/4a4/Da9A319hM=";

    private static readonly Vector3 Gold = Fire.Rgb("ff9d2e");
    private static readonly Vector3 Orange = Fire.Rgb("ff8a24");
    private static readonly Vector3 Flame = Fire.Rgb("ffc27a");

    private static readonly Shot[][] Shows =
    {
        new[]
        {
            new Shot(0.6f, Burst.Peony, 0f, 6.8f, "ff3b30", "ffc43d"), new Shot(2.4f, Burst.Chrysanthemum, -1f, 7.4f, "ff9d2e", "ffe6b0"),
            new Shot(4.2f, Burst.Ring, 1f, 7f, "4aa8ff", "ff5fa8"), new Shot(5.8f, Burst.Split, -0.8f, 7f, "46f0b0", "ffe6b0"),
            new Shot(7.4f, Burst.Palm, 0.6f, 7.2f, "ff9d2e"), new Shot(9.3f, Burst.Twinkle, 0f, 7.2f, "f3f6ff", "b06bff"),
            new Shot(11f, Burst.Peony, -1.7f, 6.6f, "b06bff", "46f0b0"), new Shot(11.5f, Burst.Peony, 1.7f, 6.9f, "ff5fa8", "ffc43d"),
            new Shot(13.3f, Burst.Year, 0f, 7.2f, "ffd36b", "ff5a3a"), new Shot(16f, Burst.Willow, -1.5f, 7.5f, "ff9d2e"),
            new Shot(16.4f, Burst.Willow, 1.5f, 7.7f, "ff9d2e"), new Shot(16.9f, Burst.Chrysanthemum, 0f, 8.1f, "ff3b30", "ff9d2e"),
        },
        new[]
        {
            new Shot(0.6f, Burst.Willow, 0f, 7.3f, "ff9d2e"), new Shot(3.2f, Burst.Palm, -1f, 7f, "ff9d2e"),
            new Shot(5.4f, Burst.Chrysanthemum, 1f, 7.3f, "ffd98a", "ff9d2e"), new Shot(7.8f, Burst.Twinkle, 0f, 7f, "fff0cf", "ff9d2e"),
            new Shot(10f, Burst.Willow, -1.7f, 7.2f, "ffd98a"), new Shot(10.4f, Burst.Willow, 1.7f, 7.5f, "ff9d2e"),
            new Shot(13.2f, Burst.Palm, 0f, 7.4f, "ff9d2e"), new Shot(15.6f, Burst.Willow, -1.6f, 7.2f, "ff9d2e"),
            new Shot(15.9f, Burst.Willow, 0f, 8f, "ffd98a"), new Shot(16.2f, Burst.Willow, 1.6f, 7.2f, "ff9d2e"),
        },
        new[]
        {
            new Shot(0.6f, Burst.Peony, 0f, 6.9f, "ff3b30", "ff9d2e"), new Shot(2.6f, Burst.Chrysanthemum, -1.1f, 7.2f, "ff5a3a", "ffd36b"),
            new Shot(4.5f, Burst.Ring, 1f, 7f, "ff3b30", "ffd36b"), new Shot(6.4f, Burst.Palm, 0f, 7.2f, "ff9d2e"),
            new Shot(8.6f, Burst.Split, 0f, 7f, "ff3b30", "ffd36b"), new Shot(10.6f, Burst.Luck, 0f, 7.2f, "ff4030", "ffc43d"),
            new Shot(13.4f, Burst.Peony, -1.6f, 6.8f, "ffc43d", "ff3b30"), new Shot(13.8f, Burst.Peony, 1.6f, 7f, "ff3b30", "ffc43d"),
            new Shot(15.8f, Burst.Willow, 0f, 7.8f, "ff9d2e"), new Shot(16.3f, Burst.Chrysanthemum, 0f, 7.5f, "ff3b30", "ff9d2e"),
        },
    };

    private readonly Shot[] _show;
    private int _next;

    public Rockets(int style, int seed) : base(7500, seed) => _show = Shows[style];

    private enum Burst
    {
        Peony,
        Chrysanthemum,
        Willow,
        Ring,
        Palm,
        Split,
        Twinkle,
        Year,
        Luck,
    }

    public override float Length => 21.5f;

    protected override void Burn(float t, float step)
    {
        while (_next < _show.Length && _show[_next].At <= t) Launch(_show[_next], _next++, t);
    }

    private void Launch(Shot shot, int index, float t)
    {
        var hole = index * 5 % 16;
        var from = new Vector3((hole / 4 - 1.5f) * 0.099f, 0.26f, (hole % 4 - 1.5f) * 0.099f);
        var reach = (1f - MathF.Exp(-ClimbDrag * Climb)) / ClimbDrag;
        var speed = new Vector3(shot.Lean / reach, (shot.High - from.Y + ClimbFall * (Climb - reach) / ClimbDrag) / reach, Fire.Around(0.3f));
        var top = Fire.Where(from, speed, ClimbDrag, ClimbFall, Climb);

        Heard(Bang.Launch, from, 0.8f);
        Fire.Flash(from, Rgb("ffd9a0"), 0.9f, 0.16f, 2f);
        Fire.Shine(Flame, 9f, from + new Vector3(0f, 0.5f, 0f));

        for (var i = Fire.Some(40); i > 0; i--)
            Fire.Add(new Spark(from, new Vector3(Fire.Around(0.85f), Fire.Any(2f, 6f), Fire.Around(0.85f)), Gold) { Life = Fire.Any(0.2f, 0.55f), Trail = 0.06f, Drag = 2.5f, Wide = 0.007f });

        for (var i = 0; i < 5; i++)
            Fire.Add(new Puff(from, new Vector3(Fire.Around(0.3f), Fire.Any(1f, 2.2f), Fire.Around(0.3f)), Flame) { Size = 0.12f, EndSize = 0.8f, Thick = 0.22f, Cool = 5f });

        Fire.Add(new Spark(from, speed, Rgb("fff0cf")) { EndColor = Gold, Turn = 0.4f, Life = Climb, Trail = 0.34f, Drag = ClimbDrag, Fall = ClimbFall, Wide = 0.02f, Power = 1.8f });

        for (var i = 1; i < 60; i++)
        {
            var at = i / 60f * Climb;
            var place = Fire.Where(from, speed, ClimbDrag, ClimbFall, at);

            Fire.Later(t + at, born => Fire.Add(new Spark(place, new Vector3(Fire.Around(0.35f), -Fire.Any(0.4f, 1.4f), Fire.Around(0.35f)), Gold)
            {
                Born = born, EndColor = Rgb("ff6a1c"), Turn = 0.4f, Life = Fire.Any(0.3f, 0.8f), Trail = 0.07f, Drag = 2f, Fall = 2.5f, Wide = 0.007f, Power = 1.3f,
            }));
        }

        Fire.Later(t + Climb, born =>
        {
            Heard(Bang.Burst, top, shot.Kind is Burst.Willow or Burst.Palm ? 0.8f : 1f);
            Fire.Flash(top, Rgb("fff6e2"), 2.6f, 0.2f, 1.5f);
            Fire.Flash(top, shot.Color, 5.5f, 0.75f, 0.3f);
            Fire.Shine(shot.Color, 150f, top);
            Open(shot, top, born);

            for (var i = 0; i < 12; i++)
            {
                var way = Fire.AnyWay();

                Fire.Add(new Puff(top + way * 0.3f, way * 1.5f, shot.Color) { EndColor = Rgb("2b2f3a"), Size = 0.5f, EndSize = 1.9f, Life = 4.2f, Thick = 0.15f, Cool = 1.5f, Fall = 0.02f });
            }
        });
    }

    private void Open(Shot shot, Vector3 at, float born)
    {
        var (color, second) = (shot.Color, shot.Second);

        switch (shot.Kind)
        {
            case Burst.Peony:
                Ball(190, way => Fire.Add(new Spark(at, way * 6.4f * Fire.Any(0.94f, 1.04f), color) { EndColor = second, Turn = 0.45f, Life = Fire.Any(1.35f, 1.75f), Trail = 0.16f, Drag = 2.5f, Fall = 1.7f, Wide = 0.021f, Power = 1.9f }));
                Ball(46, way => Fire.Add(new Spark(at, way * 2.7f, second) { Life = Fire.Any(1.1f, 1.4f), Trail = 0.09f, Drag = 2.4f, Fall = 1.5f, Wide = 0.021f, Power = 1.9f }));
                break;

            case Burst.Chrysanthemum:
                Ball(170, way => Fire.Add(new Spark(at, way * 6.8f * Fire.Any(0.9f, 1.04f), color) { EndColor = second, Turn = 0.62f, Life = Fire.Any(1.9f, 2.4f), Trail = 0.62f, Drag = 2.3f, Fall = 1.8f, Wide = 0.015f, Power = 1.5f, Twinkle = 0.9f }));
                Rustle(at, born);
                break;

            case Burst.Willow:
                Ball(135, way => Fire.Add(new Spark(at, way * 4.9f * Fire.Any(0.75f, 1.05f) + new Vector3(0f, 0.7f, 0f), color) { EndColor = Orange, Turn = 0.5f, Life = Fire.Any(2.7f, 3.6f), Trail = 1.25f, Drag = 1.45f, Fall = 2.5f, Wide = 0.012f, Power = 1.35f, Twinkle = 0.7f }));
                Rustle(at, born);
                break;

            case Burst.Ring:
                var tilt = Quaternion.CreateFromYawPitchRoll(0f, Fire.Any(0.5f, 1.2f), Fire.Around(0.45f));

                for (var i = 0; i < 74; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.Tau / 74f);

                    Fire.Add(new Spark(at, Vector3.Transform(new Vector3(cos, 0f, sin), tilt) * 7f, second) { Life = 1.5f, Trail = 0.15f, Drag = 2.5f, Fall = 1.6f, Wide = 0.024f, Power = 2f });
                }

                Ball(110, way => Fire.Add(new Spark(at, way * 3.6f, color) { Life = Fire.Any(1.4f, 1.7f), Trail = 0.14f, Drag = 2.4f, Fall = 1.6f, Wide = 0.02f, Power = 1.9f }));
                break;

            case Burst.Palm:
                OpenPalm(at, color, born);
                break;

            case Burst.Split:
                OpenSplit(at, color, second, born);
                break;

            case Burst.Twinkle:
                Ball(210, way => Fire.Add(new Spark(at, way * 4.4f * Fire.Any(0.35f, 1.1f), color) { EndColor = second, Turn = 0.5f, Life = Fire.Any(2.1f, 3.2f), Trail = 0.03f, Drag = 1.9f, Fall = 0.8f, Wide = 0.024f, Power = 2.3f, Twinkle = 1f }));
                Rustle(at, born);
                break;

            default:
                Spell(shot.Kind == Burst.Year ? YearDots : LuckDots, at, color, second);
                break;
        }
    }

    private void OpenPalm(Vector3 at, Vector3 color, float born)
    {
        for (var i = 0; i < 17; i++)
        {
            var high = Fire.Any(0.15f, 0.9f);
            var (sin, cos) = MathF.SinCos(i * Golden);
            var speed = Vector3.Normalize(new Vector3(cos * (1.1f - high * 0.6f), high, sin * (1.1f - high * 0.6f))) * Fire.Any(5.6f, 6.6f);

            Fire.Add(new Spark(at, speed, color) { EndColor = Orange, Turn = 0.6f, Life = 2.2f, Trail = 0.95f, Drag = 1.7f, Fall = 2.8f, Wide = 0.034f, Power = 1.8f });

            for (var j = 1; j <= Fire.Some(25); j++)
            {
                var after = j * 1.25f / Fire.Some(25);
                var place = Fire.Where(at, speed, 1.7f, 2.8f, after);

                Fire.Later(born + after, due => Fire.Add(new Spark(place, Fire.AnyWay() * 0.45f, Rgb("ffd98a")) { Born = due, EndColor = color, Turn = 0.3f, Life = Fire.Any(0.5f, 1.1f), Trail = 0.12f, Drag = 1.4f, Fall = 2.2f, Wide = 0.009f, Power = 1.3f, Twinkle = 0.9f }));
            }
        }
    }

    private void OpenSplit(Vector3 at, Vector3 color, Vector3 second, float born)
    {
        const float splitAt = 0.62f;

        Ball(20, way =>
        {
            var place = Fire.Where(at, way * 5.6f, 2f, 1.6f, splitAt);
            var side = Vector3.Normalize(Vector3.Cross(way, new Vector3(0.3f, 1f, 0.2f)));
            var up = Vector3.Normalize(Vector3.Cross(side, way));

            Fire.Add(new Spark(at, way * 5.6f, color) { Life = splitAt + 0.05f, Trail = 0.4f, Drag = 2f, Fall = 1.6f, Wide = 0.026f, Power = 2f });
            Fire.Later(born + splitAt, due =>
            {
                Heard(Bang.Crackle, place, 0.9f);
                Fire.Flash(place, second, 0.4f, 0.16f, 1.2f);

                for (var i = 0; i < 8; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.PI / 4f);

                    Fire.Add(new Spark(place, (side * cos + up * sin) * (i % 2 != 0 ? 2f : 3.4f), second) { Born = due, Life = 0.95f, Trail = 0.24f, Drag = 2.2f, Fall = 1.6f, Wide = 0.016f, Power = 1.9f });
                }
            });
        }, isWhole: true);
    }

    // The word is drawn facing the viewer, or it would read backwards from the other side of the yard.
    private void Spell(string dots, Vector3 at, Vector3 color, Vector3 second)
    {
        var (sin, cos) = MathF.SinCos(Fire.Facing);

        foreach (var (x, y) in Dots(dots))
        {
            var (right, deep) = (x * 11.9f, Fire.Around(0.2f));

            Fire.Add(new Spark(at, new Vector3(right * cos + deep * sin, y * 11.9f, deep * cos - right * sin), color) { EndColor = second, Turn = 0.6f, Life = Fire.Any(2.2f, 2.7f), Trail = 0.045f, Drag = 3.4f, Fall = 0.35f, Wide = 0.026f, Power = 1.9f, Twinkle = 0.35f });
        }
    }

    private static (float X, float Y)[] Dots(string packed)
    {
        var bytes = Convert.FromBase64String(packed);
        var dots = new (float, float)[bytes.Length / 2];

        for (var i = 0; i < dots.Length; i++) dots[i] = ((sbyte)bytes[i * 2] / 100f, (sbyte)bytes[i * 2 + 1] / 100f);

        return dots;
    }

    /// <summary>A soft crackle as the long sparks go out.</summary>
    private void Rustle(Vector3 at, float born)
    {
        for (var i = 0; i < 14; i++) Fire.Later(born + Fire.Any(0.7f, 1.9f), _ => Heard(Bang.Crackle, at, Fire.Any(0.25f, 0.6f)));
    }

    /// <summary>Directions spread evenly over a ball.</summary>
    private void Ball(int count, Action<Vector3> each, bool isWhole = false)
    {
        if (!isWhole) count = Fire.Some(count);

        for (var i = 0; i < count; i++)
        {
            var y = 1f - 2f * (i + 0.5f) / count;
            var flat = MathF.Sqrt(1f - y * y);
            var (sin, cos) = MathF.SinCos(i * Golden + Fire.Any() * 0.35f);

            each(new Vector3(cos * flat, y + Fire.Around(0.03f), sin * flat));
        }
    }

    private readonly struct Shot
    {
        public readonly float At, Lean, High;
        public readonly Burst Kind;
        public readonly Vector3 Color, Second;

        public Shot(float at, Burst kind, float lean, float high, string color, string? second = null)
        {
            At = at;
            Kind = kind;
            Lean = lean;
            High = high;
            Color = Fire.Rgb(color);
            Second = Fire.Rgb(second ?? color);
        }
    }
}
