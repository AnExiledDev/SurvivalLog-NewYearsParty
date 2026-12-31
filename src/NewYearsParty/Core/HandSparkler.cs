using System;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>One sparkler held in a hand: its sparks and the trail of light it leaves behind.</summary>
public sealed class HandSparkler
{
    /// <summary>Meters from the hand to the tip of a new one, and to where it goes out.</summary>
    public const float Length = 0.36f;
    public const float Stub = 0.12f;

    private const float DotGap = 0.009f;
    private const int MostDots = 40;

    private static readonly Vector3 Line = Fire.Rgb("ffe6b0");

    private readonly string _key;
    private Vector3 _tip;
    private Vector3 _speed;
    private float _owed;
    private bool _hasTip;

    public HandSparkler(string key) => _key = key;

    /// <param name="left">How much of the sparkler is left to burn, 1 when new.</param>
    /// <param name="hot">How strongly it burns, 0 to 1.</param>
    /// <param name="trail">Seconds the line of light stays.</param>
    /// <returns>Where the burning tip is.</returns>
    public Vector3 Step(Fire fire, Vector3 grip, Vector3 way, float left, float hot, float trail, float step)
    {
        var tip = grip + way * (Stub + (Length - Stub) * Math.Clamp(left, 0f, 1f));

        if (step <= 0f) return tip;

        if (_hasTip)
        {
            _speed = Vector3.Lerp(_speed, (tip - _tip) / step, 0.5f);
            DrawLine(fire, tip, hot, trail);
        }

        _tip = tip;
        _hasTip = true;

        if (hot > 0f) Sparklers.Tip(fire, _key, tip, _speed * 0.16f, hot, 1f, step);

        return tip;
    }

    /// <summary>Dots close enough to look like one line, however fast the hand moves.</summary>
    private void DrawLine(Fire fire, Vector3 tip, float hot, float trail)
    {
        var far = Vector3.Distance(_tip, tip);

        // A person who was moved to another place draws no line between the two.
        if (far > 1f) return;

        _owed += far / DotGap;

        var dots = Math.Min(MostDots, (int)_owed);

        _owed -= (int)_owed;

        if (hot <= 0f) return;

        for (var i = 1; i <= dots; i++) fire.Flash(Vector3.Lerp(_tip, tip, i / (float)dots), Line, 0.016f, trail + 0.12f, 1.5f * hot);
    }
}
