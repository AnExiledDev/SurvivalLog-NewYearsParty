using System;
using System.Linq;

namespace NewYearsParty.Core;

/// <summary>What a piece costs: its own scraps, times the one setting they all share.</summary>
public static class Cost
{
    public const int LeastPercent = 10;
    public const int MostPercent = 500;
    private const int MostOfOne = 99;

    /// <summary>The list "id:count, id:count" with each count scaled. A scrap never drops below 1 or goes over 99.</summary>
    public static string Of(string materials, int percent) =>
        string.Join(", ", materials.Split(", ").Select(pair => pair.Split(':')).Select(pair => $"{pair[0]}:{Scaled(int.Parse(pair[1]), percent)}"));

    private static int Scaled(int count, int percent) =>
        Math.Clamp((int)Math.Round(count * Math.Clamp(percent, LeastPercent, MostPercent) / 100.0, MidpointRounding.AwayFromZero), 1, MostOfOne);
}
