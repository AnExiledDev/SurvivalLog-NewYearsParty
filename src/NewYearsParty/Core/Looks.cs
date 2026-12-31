using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace NewYearsParty.Core;

/// <summary>One of the two sets of looks for the game's furniture. The id is in saves.</summary>
public sealed record LookTheme(int SkinId, int Style, Phrase Name);

/// <param name="ResName">The game's prefab that is dressed up.</param>
/// <param name="Material">Part of the name of the prefab's material that gets the new paint.</param>
public sealed record DressedFurniture(string Key, string ResName, string Material);

/// <summary>One piece of furniture in one theme.</summary>
public sealed record FurnitureLook(DressedFurniture Furniture, LookTheme Theme)
{
    private const string Ending = "_NewYear";

    public string Part => $"look_{Furniture.Key}_{Theme.Style}";
    public string ModelFile => Part + ".piece";
    public string ResName => Furniture.ResName + Ending + Theme.Style;
}

/// <summary>The festive looks for furniture the player already owns.</summary>
public static class Looks
{
    public static readonly IReadOnlyList<LookTheme> Themes = new[]
    {
        new LookTheme(748, 0, Texts.Midnight),
        new LookTheme(749, 1, Texts.Lunar),
    };

    public static readonly IReadOnlyList<DressedFurniture> Furniture = new DressedFurniture[]
    {
        new("fridge", "P_Refrigerator_002_S1_M03", "M_Refrigerator_002"),
        new("stove", "P_GasStoves_001_S1_M002", "M_GasStoves"),
        new("microwave", "P_Microwave_002_S1_M01", "M_Microwave"),
        new("doublebed", "P_DoubleBed_003_S1_M01", "M_DoubleBed"),
        new("singlebed", "P_SingleBed_002_S1_M01", "M_SingleBed"),
        new("beanbag", "P_LazySofa_002_S1_M04", "M_LazySofa"),
        new("cupboard", "P_Cupboard_002_S1_M03", "M_Cupboard"),
        new("toolcabinet", "P_ToolCabinet_001_S1_M02", "M_ToolCabinet"),
        new("washer", "P_WashingMachine_002_S1_M01", "M_WashingMachine"),
        new("aircon", "P_Airconditioner_004_S1_M01", "M_Airconditioner"),
        new("power", "P_Power_Station", "M_Power_Station"),
        new("generator", "P_FuelPowered", "M_FuelPowered"),
        new("shelf", "P_Shelf_013_S1A_M01", "M_Shelf_013"),
        new("cabinet", "P_Cabinet_015_S1_M01", "M_Cabinet_015"),
        new("door", "P_Door_027_S1_M01", "M_Door_027"),
        new("picture", "P_HangingPictures_014_S1_M01", "M_HangingPictures"),
    };

    public static readonly IReadOnlyList<FurnitureLook> All = Furniture.SelectMany(furniture => Themes.Select(theme => new FurnitureLook(furniture, theme))).ToArray();

    private static readonly Dictionary<(string, int), FurnitureLook> ByFurniture = All.ToDictionary(look => (look.Furniture.ResName, look.Theme.SkinId));
    private static readonly Dictionary<string, FurnitureLook> ByResName = All.ToDictionary(look => look.ResName, StringComparer.Ordinal);

    public static LookTheme? Theme(int skinId)
    {
        for (var i = 0; i < Themes.Count; i++)
            if (Themes[i].SkinId == skinId) return Themes[i];

        return null;
    }

    public static FurnitureLook? Of(string? stockResName, int skinId) => stockResName != null && ByFurniture.TryGetValue((stockResName, skinId), out var look) ? look : null;

    public static FurnitureLook? OfResName(string? resName) => resName != null && ByResName.TryGetValue(resName, out var look) ? look : null;
}
