namespace NewYearsParty.Core;

/// <summary>What the player has set, as the rest of the mod reads it. The plugin keeps it up to date.</summary>
public static class Options
{
    public static int WallScraps { get; set; } = 2;
    public static int FloorScraps { get; set; } = 2;
    public static int FountainSeconds { get; set; } = 24;
    public static int SparklerSeconds { get; set; } = 40;

    /// <summary>How many sparks are drawn, from 0.1 to 1.</summary>
    public static float SparkShare { get; set; } = 1f;

    /// <summary>From 0 to 1.</summary>
    public static float Volume { get; set; } = 0.6f;

    public static bool PeopleWave { get; set; } = true;
    public static int WaveMeters { get; set; } = 6;

    /// <summary>From 0, which is off, to 2.</summary>
    public static float BallLight { get; set; } = 1f;

    public static bool HasLooks { get; set; } = true;
    public static bool IsUninstalling { get; set; }

    public static int ScrapsFor(Paper paper) => paper.Kind == PaperKind.Wall ? WallScraps : FloorScraps;
}
