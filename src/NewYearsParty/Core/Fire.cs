using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>One flying spark. Where it is at any moment follows from how it started, so nothing is moved step by step.</summary>
public struct Spark
{
    public Vector3 From, Speed, Color, EndColor;

    /// <summary>When it was born, on the fire's own clock.</summary>
    public float Born;

    /// <summary>Seconds it lives, and seconds of its path that stay lit behind it.</summary>
    public float Life, Trail;

    /// <summary>Half the width of its core in metres.</summary>
    public float Wide;

    public float Drag, Fall, Power;

    /// <summary>The part of its life at which it turns to <see cref="EndColor"/>. Above 1 it never does.</summary>
    public float Turn;

    /// <summary>How strongly it flickers near the end, 0 to 1.</summary>
    public float Twinkle;

    internal float Seed;

    public Spark(Vector3 from, Vector3 speed, Vector3 color)
    {
        this = default;
        From = from;
        Speed = speed;
        Color = EndColor = color;
        Born = float.NaN;
        Life = 1f;
        Trail = 0.1f;
        Wide = 0.006f;
        Drag = 1f;
        Fall = 5f;
        Power = 1.6f;
        Turn = 2f;
    }
}

/// <summary>A soft round flash.</summary>
public struct Glow
{
    public Vector3 At, Color, Speed;
    public float Born, Size, Life, Power;
}

/// <summary>A puff of smoke, lit by the fire at first.</summary>
public struct Puff
{
    public Vector3 From, Speed, Color, EndColor;
    public float Born, Life, Size, EndSize, Drag, Fall, Thick, Cool;
    internal float Seed;

    public Puff(Vector3 from, Vector3 speed, Vector3 color)
    {
        this = default;
        From = from;
        Speed = speed;
        Color = color;
        EndColor = Fire.Rgb("4a4a50");
        Life = 3f;
        Size = 0.05f;
        EndSize = 0.5f;
        Drag = 1.4f;
        Fall = -0.12f;
        Thick = 0.2f;
        Cool = 1.6f;
    }
}

/// <summary>
/// Everything one firework has in the air: sparks, flashes, smoke, and what is still to come. The places are measured
/// from the piece, with Y up and the floor at 0.
/// </summary>
public sealed class Fire
{
    private const float FrameJitter = 0.016f;
    private const float FloorGap = 0.006f;

    private readonly Spark[] _sparks;
    private readonly Glow[] _glows;
    private readonly Puff[] _puffs = new Puff[140];
    private readonly List<(float Due, Action<float> Do)> _later = new();
    private readonly Dictionary<string, float> _carried = new();
    private readonly Random _random;
    private int _nextSpark, _nextGlow, _nextPuff;

    public Fire(int sparks, int seed, int glows = 160)
    {
        _glows = new Glow[glows];
        _sparks = new Spark[sparks];
        _random = new Random(seed);
    }

    /// <summary>Seconds since it was lit.</summary>
    public float Now { get; private set; }

    /// <summary>How many of the sparks are made, 0.1 to 1.</summary>
    public float Share { get; set; } = 1f;

    /// <summary>Which way the viewer is, as an angle round Y, for a burst that spells something.</summary>
    public float Facing { get; set; }

    /// <summary>Whether sparks bounce on a floor at Y 0.</summary>
    public bool HasFloor { get; set; } = true;

    public Vector3 LampColor { get; private set; }

    public Vector3 LampAt { get; private set; }

    /// <summary>How bright the light on the room is right now.</summary>
    public float LampPower { get; private set; }

    public ReadOnlySpan<Spark> Sparks => _sparks;

    public ReadOnlySpan<Glow> Glows => _glows;

    public ReadOnlySpan<Puff> Puffs => _puffs;

    /// <summary>A color written as six hex digits, as the brightness the screen gives it.</summary>
    public static Vector3 Rgb(string hex)
    {
        float Part(int at)
        {
            var c = int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255f;

            return c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        }

        return new Vector3(Part(0), Part(2), Part(4));
    }

    public static float Ease(float t, float from, float to)
    {
        var k = Math.Clamp((t - from) / (to - from), 0f, 1f);

        return k * k * (3f - 2f * k);
    }

    /// <summary>Where something thrown is after some seconds of drag and fall, with no floor in the way.</summary>
    public static Vector3 Where(Vector3 from, Vector3 speed, float drag, float fall, float seconds)
    {
        var reach = (1f - MathF.Exp(-drag * seconds)) / drag;
        var at = from + speed * reach;

        at.Y -= fall * (seconds - reach) / drag;

        return at;
    }

    /// <summary>Where a spark is, after bouncing on the floor if there is one.</summary>
    public Vector3 PlaceOf(in Spark spark, float seconds)
    {
        var at = Where(spark.From, spark.Speed, spark.Drag, spark.Fall, seconds);

        if (HasFloor && at.Y < FloorGap && spark.From.Y >= 0f)
        {
            var under = FloorGap - at.Y;

            at.Y = FloorGap + 0.55f * under * MathF.Exp(-7f * under);
        }

        return at;
    }

    /// <summary>A random number from 0 to 1.</summary>
    public float Any() => (float)_random.NextDouble();

    public float Any(float from, float to) => from + (to - from) * Any();

    /// <summary>A random number from minus <paramref name="reach"/> to plus it.</summary>
    public float Around(float reach) => (Any() - 0.5f) * 2f * reach;

    /// <summary>A random direction, one metre long.</summary>
    public Vector3 AnyWay()
    {
        var y = Around(1f);
        var angle = Any() * MathF.Tau;
        var flat = MathF.Sqrt(1f - y * y);

        return new Vector3(MathF.Cos(angle) * flat, y, MathF.Sin(angle) * flat);
    }

    /// <summary>How many to make this frame for a steady number a second. The part of one left over is kept for the next.</summary>
    public int Rate(string key, float perSecond, float step, bool isSpark = true)
    {
        var due = _carried.GetValueOrDefault(key) + perSecond * step * (isSpark ? Share : 1f);
        var whole = (int)due;

        _carried[key] = due - whole;

        return whole;
    }

    /// <summary>How many of a burst of <paramref name="count"/> to make.</summary>
    public int Some(int count) => Math.Max(1, (int)MathF.Round(count * Share));

    /// <summary>Adds a spark, over the oldest one when there is no room, and returns when it was born.</summary>
    public float Add(Spark spark)
    {
        if (float.IsNaN(spark.Born)) spark.Born = Now - Any() * FrameJitter;

        spark.Seed = Any();
        _sparks[_nextSpark] = spark;
        _nextSpark = (_nextSpark + 1) % _sparks.Length;

        return spark.Born;
    }

    public void Flash(Vector3 at, Vector3 color, float size, float life, float power)
    {
        _glows[_nextGlow] = new Glow { At = at, Color = color, Size = size, Life = life, Power = power, Born = Now };
        _nextGlow = (_nextGlow + 1) % _glows.Length;
    }

    public void Add(Puff puff)
    {
        puff.Born = Now;
        puff.Seed = Any();
        _puffs[_nextPuff] = puff;
        _nextPuff = (_nextPuff + 1) % _puffs.Length;
    }

    /// <summary>Does something once <paramref name="due"/> comes, and tells it that time so it can start on the dot.</summary>
    public void Later(float due, Action<float> todo) => _later.Add((due, todo));

    /// <summary>Lights the room. A weaker light never dims a stronger one that is still fading.</summary>
    public void Shine(Vector3 color, float power, Vector3 at)
    {
        if (power < LampPower) return;

        LampColor = color;
        LampPower = power;
        LampAt = at;
    }

    /// <summary>Moves the clock on and does what has come due.</summary>
    public void Step(float seconds)
    {
        Now += seconds;
        LampPower *= MathF.Exp(-7f * seconds);

        // What comes due can add more, which waits for its own time.
        for (var i = 0; i < _later.Count; i++)
        {
            var (due, todo) = _later[i];

            if (due > Now) continue;

            _later[i] = _later[^1];
            _later.RemoveAt(_later.Count - 1);
            i--;
            todo(due);
        }
    }

    /// <summary>Whether anything can still be seen or is still to come.</summary>
    public bool IsOver
    {
        get
        {
            if (_later.Count > 0) return false;

            foreach (ref readonly var spark in Sparks)
                if (spark.Life > 0f && Now - spark.Born < spark.Life + spark.Trail) return false;

            foreach (ref readonly var puff in Puffs)
                if (puff.Life > 0f && Now - puff.Born < puff.Life) return false;

            return true;
        }
    }
}
