using System;
using System.Numerics;

namespace NewYearsParty.Core;

/// <summary>What a firework sounds like at a moment. The names are what is heard.</summary>
public enum Bang
{
    Launch,
    Burst,
    Crackle,
}

/// <summary>One firework that has been lit.</summary>
public abstract class Firework
{
    protected Firework(int sparks, int seed) => Fire = new Fire(sparks, seed);

    public Fire Fire { get; }

    /// <summary>Seconds it burns. What is in the air by then still falls.</summary>
    public abstract float Length { get; }

    /// <summary>How loud its steady hiss is now, 0 to 1.</summary>
    public float Hiss { get; protected set; }

    /// <summary>Called for each bang, with where it was and how loud, 0 to 1.</summary>
    public Action<Bang, Vector3, float> Heard { get; set; } = (_, _, _) => { };

    /// <summary>Whether it has burned out and nothing is left in the air.</summary>
    public bool IsOver => Fire.Now >= Length && Fire.IsOver;

    public void Step(float seconds)
    {
        Fire.Step(seconds);
        Hiss = 0f;

        if (Fire.Now < Length) Burn(Fire.Now, seconds);
    }

    protected abstract void Burn(float t, float step);

    protected static Vector3 Rgb(string hex) => Fire.Rgb(hex);
}
