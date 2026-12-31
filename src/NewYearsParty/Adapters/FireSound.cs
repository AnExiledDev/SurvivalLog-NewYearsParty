using System;
using ExiledToolkit.Game;
using NewYearsParty.Core;
using UnityEngine;
using Numerics = System.Numerics;

namespace NewYearsParty.Adapters;

/// <summary>Plays the bangs through the game's sound effects volume. It runs only while something burns, and a moment after.</summary>
internal static class FireSound
{
    // The last boom takes this long to fade.
    private const float RingOut = 3f;
    private const float HalfLoudAt = 28f;

    private static Bangs? _bangs;
    private static GameSound? _sound;
    private static float _quiet;
    private static float _hiss;

    public static Action<string> Log { get; set; } = _ => { };

    public static void Bang(Bang bang, float loud, UnityEngine.Vector3 at)
    {
        if (Options.Volume <= 0f || Camera.main is not { } camera || camera == null) return;

        var way = at - camera.transform.position;
        var far = way.magnitude;

        _bangs?.Add(bang, loud * Nearness(far), far > 0.1f ? UnityEngine.Vector3.Dot(way / far, camera.transform.right) * 1.5f : 0f);
    }

    public static void Hiss(float level, UnityEngine.Vector3 at)
    {
        if (level > 0f && Camera.main is { } camera && camera != null) _hiss = Math.Min(1f, _hiss + level * Nearness((at - camera.transform.position).magnitude));
    }

    /// <summary>Once a frame, after every firework has had its say.</summary>
    public static void Update(bool isBurning, float seconds)
    {
        _bangs?.SetHiss(_hiss);
        _hiss = 0f;

        if (isBurning && Options.Volume > 0f)
        {
            _quiet = 0f;
            _bangs ??= new Bangs();
            _sound ??= new GameSound(GameSoundBus.Effects, _bangs.Mix, Log);

            if (!_sound.IsPlaying && !_sound.HasFailed) _sound.Play();
        }

        if (_sound is not { IsPlaying: true }) return;

        _sound.SetVolume(Options.Volume);
        _sound.Update();
        _quiet += isBurning ? 0f : seconds;

        if (_quiet > RingOut || Options.Volume <= 0f) _sound.Stop();
    }

    private static float Nearness(float far) => 1f / (1f + far * far / (HalfLoudAt * HalfLoudAt));
}
