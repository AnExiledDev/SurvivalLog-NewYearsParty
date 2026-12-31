using System;
using System.Collections.Generic;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>Where a person's hands and body are at one moment of a move.</summary>
/// <param name="Right">The right hand from its shoulder, in arm lengths: out to the side, up, and forward.</param>
/// <param name="Left">The same for the left hand.</param>
/// <param name="Hop">How high they jump, in meters.</param>
/// <param name="Beat">Which jump they are in. It lands on whole numbers.</param>
/// <param name="Lean">How far they bend forward, as an angle. The other angles are to the left (<paramref name="Roll"/>, <paramref name="Yaw"/>), up for the head (<paramref name="Up"/>), and round in a circle (<paramref name="Spin"/>).</param>
public readonly record struct WavePose(Vector3 Right, Vector3 Left, float Hop = 0f, float Beat = 0f, float Lean = 0f, float Roll = 0f, float Yaw = 0f, float Up = 0f, float Spin = 0f)
{
    /// <summary>Seconds the line of light behind the sparkler stays in the air.</summary>
    public float Trail { get; init; } = 0.5f;

    /// <summary>How still the sparkler is held in the hand, 0 to 1, so its tip draws a clean shape.</summary>
    public float Steady { get; init; }
}

/// <summary>What people do with a sparkler in their hand. Each move runs a few seconds and flows into the next.</summary>
public static class WaveMoves
{
    /// <summary>Seconds one move lasts.</summary>
    public const float MoveSeconds = 3.4f;

    private const float Blend = 0.5f;
    private const int Twirls = 2;

    private static readonly Func<float, WavePose>[] OneHand = { Wave, Circles, Cheer, Eight, Twirl, Gaze, DrawHeart };
    private static readonly Func<float, WavePose>[] TwoHands = { Both, Twirl, Cheer, Drum };

    /// <param name="seconds">Since this person started.</param>
    /// <param name="person">Any number that stays the same for one person, so people don't all do the same thing.</param>
    public static WavePose At(float seconds, int person, bool hasTwo)
    {
        var moves = hasTwo ? TwoHands : OneHand;
        var move = (int)(seconds / MoveSeconds);
        var into = seconds - move * MoveSeconds;
        var now = moves[Index(move + person, moves.Length)](into);

        if (move == 0 || into >= Blend) return now;

        var before = moves[Index(move - 1 + person, moves.Length)](MoveSeconds + into);
        var part = Fire.Ease(into, 0f, Blend);

        return new WavePose(Vector3.Lerp(before.Right, now.Right, part), Vector3.Lerp(before.Left, now.Left, part), Mix(before.Hop, now.Hop, part), part > 0.5f ? now.Beat : before.Beat,
            Mix(before.Lean, now.Lean, part), Mix(before.Roll, now.Roll, part), Mix(before.Yaw, now.Yaw, part), Mix(before.Up, now.Up, part), now.Spin)
        {
            Trail = now.Trail,
            Steady = Mix(before.Steady, now.Steady, part),
        };
    }

    private static int Index(int i, int count) => (i % count + count) % count;

    private static float Mix(float from, float to, float part) => from + (to - from) * part;

    private static WavePose Wave(float t)
    {
        var a = MathF.Sin(t * 6.6f);

        return new WavePose(new(0.12f + 0.62f * a, 0.86f - 0.22f * a * a, 0.3f), new(0.42f, 0.32f + 0.22f * MathF.Sin(t * 13.2f), 0.42f), 0.05f, t * 1.05f, Roll: -0.12f * a, Yaw: 0.1f * a, Up: 0.24f);
    }

    private static WavePose Circles(float t)
    {
        var (sin, cos) = MathF.SinCos(t * 7.4f);

        return new WavePose(new(0.05f + 0.42f * cos, 0.3f + 0.42f * sin, 0.66f), new(0.45f, -0.1f + 0.12f * sin, 0.45f), 0.02f, t * 1.18f, Roll: 0.05f * cos, Yaw: 0.12f * cos, Up: 0.05f);
    }

    private static WavePose Eight(float t)
    {
        var a = t * 4.6f;
        var sin = MathF.Sin(a);

        return new WavePose(new(0.02f + 0.6f * sin, 0.28f + 0.34f * MathF.Sin(a * 2f), 0.6f), new(0.5f, 0f, 0.4f), 0.015f, t * 1.46f, Roll: 0.08f * sin, Yaw: -0.2f * sin, Up: 0.05f);
    }

    private static WavePose DrawHeart(float t)
    {
        var a = t * 4.2f;
        var x = MathF.Pow(MathF.Sin(a), 3f);
        var y = (13f * MathF.Cos(a) - 5f * MathF.Cos(2f * a) - 2f * MathF.Cos(3f * a) - MathF.Cos(4f * a)) / 16f;

        return new WavePose(new(0.42f + 0.36f * x, 0.52f + 0.36f * y, 0.42f), new(0.4f, -0.35f, 0.45f), Beat: t, Lean: 0.03f, Up: 0.12f) { Trail = 1.45f, Steady = 1f };
    }

    private static WavePose Cheer(float t)
    {
        var a = MathF.Sin(t * 11f);

        return new WavePose(new(0.32f + 0.16f * a, 0.88f, 0.16f), new(0.32f - 0.16f * a, 0.88f, 0.16f), 0.17f, t * 1.75f, -0.07f, 0.05f * a, Up: 0.42f);
    }

    private static WavePose Both(float t)
    {
        var (sin, cos) = MathF.SinCos(t * 6.4f);
        var hand = new Vector3(0.42f + 0.36f * cos, 0.3f + 0.4f * sin, 0.55f);

        return new WavePose(hand, hand, 0.05f, t * 1.02f, -0.03f, Up: 0.15f);
    }

    private static WavePose Drum(float t)
    {
        var a = MathF.Sin(t * 9f);

        return new WavePose(new(0.3f, 0.45f + 0.4f * a, 0.55f), new(0.3f, 0.45f - 0.4f * a, 0.55f), 0.05f, t * 1.43f, Roll: 0.09f * a, Yaw: 0.14f * a, Up: 0.18f);
    }

    private static WavePose Twirl(float t)
    {
        var part = Fire.Ease(t, 0.1f, MoveSeconds - 0.35f);

        return new WavePose(new(0.92f, 0.18f + 0.2f * MathF.Sin(part * MathF.Tau * Twirls), 0.1f), new(0.86f, 0.25f, 0.1f), 0.03f, t * 1.6f, -0.05f, 0.06f, Up: 0.1f, Spin: MathF.Tau * Twirls * part);
    }

    private static WavePose Gaze(float t) =>
        new(new(0.38f, 0.12f + 0.07f * MathF.Sin(t * 3f), 0.62f), new(0.2f, 0.72f + 0.04f * MathF.Sin(t * 5f), 0.5f), 0.025f, t * 1.2f, -0.08f, 0.05f * MathF.Sin(t * 2.2f), Up: 0.55f);
}
