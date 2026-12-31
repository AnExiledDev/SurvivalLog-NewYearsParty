using System;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using DecorTab = HomeDecor.Core.DecorTab;
using GuestPiece = HomeDecor.Core.GuestPiece;
using GuestPieces = HomeDecor.Core.GuestPieces;
using NewYearsParty.Core;

namespace NewYearsParty.Adapters;

/// <summary>
/// Takes this mod out of the save while uninstall prep is on: our wallpaper and floors go back to the home's own, and
/// furniture wearing one of our looks goes back to its normal look. Home Decor saves each placed piece as a stock one
/// every time, so only pieces still waiting for a beacon move are changed here.
/// </summary>
internal static class UninstallPrep
{
    private static readonly SweepRequest Request = new();
    private static bool _isTakingOff;
    private static Action<string> _log = _ => { };

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _log = log;
        hooks.Patch(typeof(UninstallPrep), typeof(BattleLogicWorld), "SaveGame", prefix: nameof(BeforeSave), consequence: "uninstall prep does not clean the save");
    }

    public static void Changed()
    {
        if (Options.IsUninstalling) Request.Ask();
    }

    /// <summary>For the setting that turns the furniture looks off.</summary>
    public static void TakeOffLooks() => _isTakingOff = true;

    public static void Tick()
    {
        if (_isTakingOff)
        {
            _isTakingOff = false;
            FurnitureLooks.TakeOffAll(GameSingleton.Existing<BattleLogicWorld>());
        }

        if (!Request.IsAsked) return;

        var world = GameSingleton.Existing<BattleLogicWorld>();

        if (Request.Take(Options.IsUninstalling, world?._AgentManager != null)) Clean(world!);
    }

    private static void BeforeSave(BattleLogicWorld __instance, GameSaveData __0)
    {
        if (!Options.IsUninstalling || __instance == null) return;

        try
        {
            Clean(__instance);
            CleanMoves(__0?._CurSave_k__BackingField);
        }
        catch (Exception ex)
        {
            _log($"uninstall prep could not clean the save: {ex}");
        }
    }

    private static void Clean(BattleLogicWorld world)
    {
        var papers = 0;

        if (world._RenovationManager?._styleMap is { } styles)
        {
            var ours = new System.Collections.Generic.List<string>();

            foreach (var pair in styles)
                if (Papers.OfStyle(pair.Value) != null) ours.Add(pair.Key);

            foreach (var unit in ours) styles.Remove(unit);

            papers = ours.Count;
        }

        var looks = FurnitureLooks.TakeOffAll(world);

        if (papers + looks > 0) _log($"uninstall prep: {papers} walls and floors and {looks} furniture looks are back to normal. Save, quit and remove the mod's DLL.");
    }

    private static void CleanMoves(SaveChildData? save)
    {
        if (save?._BeaconMoveInQueue_k__BackingField is not { } queue) return;

        foreach (var waiting in queue)
        {
            if (waiting == null || Pieces.Of(waiting._FurnitureConfigId_k__BackingField) is not { } piece || GuestPieces.StockTwin(piece.Furniture) is not int stock) continue;

            waiting._FurnitureConfigId_k__BackingField = stock;
            _log($"uninstall prep: a {piece.LogName} waiting to be moved is now a stock piece");
        }
    }
}
