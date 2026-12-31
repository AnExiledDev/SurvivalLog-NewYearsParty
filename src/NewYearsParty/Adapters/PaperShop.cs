using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using NewYearsParty.Core;

namespace NewYearsParty.Adapters;

/// <summary>
/// Pays for our wallpaper and floors with scraps. The game's Renovation tab counts and takes an item for each style, so
/// for our styles it is told how many the player's scraps pay for, and the scraps are taken instead. Nothing of ours is
/// ever in a bag, so nothing is left behind when the mod is removed. All three targets were checked in
/// GameAssembly.dll: no relative jump or call in their first 14 bytes.
/// </summary>
internal static class PaperShop
{
    private const int ScrapPaper = 20001;
    private const int WoodChips = 20005;

    /// <summary>What the game itself answers while its free build cheat is on.</summary>
    private const int FreeCount = 5;

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        const string ifMissed = "the mod's wallpaper and floors cannot be put up";

        _hooks = hooks;
        hooks.Patch(typeof(PaperShop), typeof(RenovationManager), "GetRenovationOwnedCount", prefix: nameof(Count), consequence: ifMissed);
        hooks.Patch(typeof(PaperShop), typeof(RenovationManager), "HasEnoughRenovationItem", prefix: nameof(HasEnough), consequence: ifMissed);
        hooks.Patch(typeof(PaperShop), typeof(RenovationManager), "CostRenovationItem", prefix: nameof(Pay), consequence: ifMissed);
    }

    private static bool Count(BattleLogicWorld __0, long __1, int __2, ref int __result)
    {
        if (Papers.OfItem(__2) is not { } paper) return true;

        __result = GmFreeBuild.Enabled ? FreeCount : Held(__0, __1, paper) / Options.ScrapsFor(paper);

        return false;
    }

    private static bool HasEnough(BattleLogicWorld __0, long __1, int __2, int __3, ref bool __result)
    {
        if (Papers.OfItem(__2) is not { } paper) return true;

        __result = GmFreeBuild.Enabled || Held(__0, __1, paper) >= __3 * Options.ScrapsFor(paper);

        return false;
    }

    private static bool Pay(BattleLogicWorld __0, long __1, int __2, int __3)
    {
        if (Papers.OfItem(__2) is not { } paper) return true;

        try
        {
            var price = __3 * Options.ScrapsFor(paper);

            // The game takes whatever is there when there is too little, so count first.
            if (GmFreeBuild.Enabled || price <= 0 || Held(__0, __1, paper) < price) return false;

            var cost = new Il2CppSystem.Collections.Generic.Dictionary<int, int>();

            cost[Scrap(paper)] = price;
            __0._ItemManager.BatchCostItems(__1, cost, false);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("paying for wallpaper", ex);
        }

        return false;
    }

    private static int Held(BattleLogicWorld world, long role, Paper paper) => world?._ItemManager is { } items ? items.GetCostableItemCount(role, Scrap(paper)) : 0;

    private static int Scrap(Paper paper) => paper.Kind == PaperKind.Wall ? ScrapPaper : WoodChips;
}
