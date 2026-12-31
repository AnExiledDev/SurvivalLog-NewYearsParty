using System;
using System.Threading;

namespace NewYearsParty.Core;

/// <summary>
/// The sound of the fireworks. Every bang is made up once from noise, then mixed as it is needed. The game thread asks
/// for bangs and the sound thread plays them, so they only share a small queue and the hiss level.
/// </summary>
public sealed class Bangs
{
    private const int Rate = 48000;
    private const int Voices = 28;
    private const int QueueSize = 64;
    private const int BurstKinds = 3;
    private const int CrackleKinds = 4;

    private readonly float[] _launch;
    private readonly float[][] _bursts = new float[BurstKinds][];
    private readonly float[][] _crackles = new float[CrackleKinds][];
    private readonly float[] _hiss;

    private readonly Voice[] _voices = new Voice[Voices];
    private readonly Voice[] _queue = new Voice[QueueSize];
    private readonly Random _random = new(3);
    private int _asked, _taken;
    private float _wantHiss, _hissNow;
    private int _hissAt;

    public Bangs()
    {
        var random = new Random(11);

        _launch = Launch(random);

        for (var i = 0; i < BurstKinds; i++) _bursts[i] = Burst(random, 0.75f + i * 0.25f);
        for (var i = 0; i < CrackleKinds; i++) _crackles[i] = Crackle(random);

        _hiss = Hiss(random);
    }

    /// <summary>Asks for one bang. <paramref name="side"/> is -1 for the left ear and 1 for the right.</summary>
    public void Add(Bang bang, float loud, float side)
    {
        // A full queue means nobody is listening, and an old bang is no use later.
        if (loud <= 0f || _asked - Volatile.Read(ref _taken) >= QueueSize) return;

        var clip = bang switch
        {
            Bang.Launch => _launch,
            Bang.Burst => _bursts[_random.Next(BurstKinds)],
            _ => _crackles[_random.Next(CrackleKinds)],
        };

        side = Math.Clamp(side, -1f, 1f) * 0.7f;
        _queue[_asked % QueueSize] = new Voice { Clip = clip, Speed = 0.9f + 0.2f * _random.NextSingle(), Left = loud * MathF.Sqrt((1f - side) / 2f), Right = loud * MathF.Sqrt((1f + side) / 2f) };
        Volatile.Write(ref _asked, _asked + 1);
    }

    /// <summary>How loud the steady hiss of burning sparks is, 0 to 1.</summary>
    public void SetHiss(float level) => Volatile.Write(ref _wantHiss, level);

    /// <summary>Fills one buffer of left and right samples. Runs on the sound thread.</summary>
    public void Mix(Span<float> samples)
    {
        samples.Clear();

        while (_taken != Volatile.Read(ref _asked))
        {
            Start(_queue[_taken % QueueSize]);
            Volatile.Write(ref _taken, _taken + 1);
        }

        for (var i = 0; i < _voices.Length; i++)
        {
            ref var voice = ref _voices[i];

            if (voice.Clip == null) continue;

            for (var at = 0; at + 1 < samples.Length; at += 2)
            {
                var whole = (int)voice.At;

                if (whole + 1 >= voice.Clip.Length)
                {
                    voice.Clip = null;

                    break;
                }

                var sample = voice.Clip[whole] + (voice.Clip[whole + 1] - voice.Clip[whole]) * (voice.At - whole);

                samples[at] += sample * voice.Left;
                samples[at + 1] += sample * voice.Right;
                voice.At += voice.Speed;
            }
        }

        var want = Volatile.Read(ref _wantHiss);

        for (var at = 0; at + 1 < samples.Length; at += 2)
        {
            _hissNow += (want - _hissNow) * 0.0004f;

            var hiss = _hiss[_hissAt] * _hissNow;

            _hissAt = (_hissAt + 1) % _hiss.Length;

            // Loud bangs together are squeezed, so they never crack.
            samples[at] = MathF.Tanh(samples[at] + hiss);
            samples[at + 1] = MathF.Tanh(samples[at + 1] + hiss);
        }
    }

    private void Start(in Voice voice)
    {
        var place = 0;

        for (var i = 0; i < _voices.Length; i++)
        {
            if (_voices[i].Clip == null)
            {
                place = i;

                break;
            }

            if (_voices[i].At > _voices[place].At) place = i;
        }

        _voices[place] = voice;
    }

    /// <summary>A thump from the tube, then a whistle that climbs and fades.</summary>
    private static float[] Launch(Random random)
    {
        var clip = new float[(int)(Rate * 1.05f)];
        float low = 0f, air = 0f, turn = 0f;

        for (var i = 0; i < clip.Length; i++)
        {
            var t = i / (float)Rate;
            var noise = Noise(random);

            low += (noise - low) * 0.03f;
            air += (noise - air) * 0.25f;
            turn += MathF.Tau * (1500f + 1500f * t + 40f * MathF.Sin(t * 60f)) / Rate;

            var thump = (MathF.Sin(MathF.Tau * (70f * t - 40f * t * t)) * 0.8f + low * 3f) * MathF.Exp(-16f * t);
            var climb = Fire.Ease(t, 0.03f, 0.2f) * (1f - Fire.Ease(t, 0.55f, 1.05f));

            clip[i] = 0.7f * thump + climb * (0.05f * MathF.Sin(turn) + 0.16f * (noise - air));
        }

        return clip;
    }

    /// <summary>A sharp crack, a deep boom under it and a long rumble after.</summary>
    private static float[] Burst(Random random, float deep)
    {
        var clip = new float[(int)(Rate * 2.2f)];
        float low = 0f, lower = 0f, mid = 0f;

        for (var i = 0; i < clip.Length; i++)
        {
            var t = i / (float)Rate;
            var noise = Noise(random);

            mid += (noise - mid) * 0.2f;
            low += (noise - low) * 0.035f / deep;
            lower += (low - lower) * 0.05f;

            var boom = MathF.Sin(MathF.Tau * (62f / deep) * (t + 0.03f * (1f - MathF.Exp(-30f * t)))) * MathF.Exp(-6.5f * t);

            clip[i] = (0.5f * mid * MathF.Exp(-38f * t) + 2.4f * low * MathF.Exp(-9f * t) + 4f * lower * MathF.Exp(-2.4f * t) + 0.75f * boom) * MathF.Min(1f, t * 1500f) * (1f - Fire.Ease(t, 1.7f, 2.2f));
        }

        return clip;
    }

    private static float[] Crackle(Random random)
    {
        var clip = new float[(int)(Rate * 0.09f)];
        var soft = 0f;

        for (var i = 0; i < clip.Length; i++)
        {
            var t = i / (float)Rate;

            soft += (Noise(random) - soft) * 0.5f;
            clip[i] = 0.55f * soft * MathF.Exp(-75f * t) * (1f - Fire.Ease(t, 0.06f, 0.09f));
        }

        return clip;
    }

    /// <summary>A few seconds of fizz with small pops in it. Its end fades into its start, so it loops without a click.</summary>
    private static float[] Hiss(Random random)
    {
        const int Fade = Rate / 4;

        var length = Rate * 3;
        var raw = new float[length + Fade];
        float soft = 0f, pop = 0f;

        for (var i = 0; i < raw.Length; i++)
        {
            var noise = Noise(random);

            soft += (noise - soft) * 0.35f;
            pop = random.NextSingle() < 0.0011f ? 0.3f + 0.7f * random.NextSingle() : pop * 0.992f;
            raw[i] = 0.11f * (noise - soft) + 0.3f * pop * noise;
        }

        var clip = new float[length];

        for (var i = 0; i < length; i++)
        {
            var part = MathF.Min(1f, i / (float)Fade);

            clip[i] = raw[i] * part + (i < Fade ? raw[length + i] * (1f - part) : 0f);
        }

        return clip;
    }

    private static float Noise(Random random) => random.NextSingle() * 2f - 1f;

    private struct Voice
    {
        public float[]? Clip;
        public float At, Speed, Left, Right;
    }
}
