using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using NewYearsParty.Core;

namespace NewYearsParty.Adapters;

/// <summary>
/// The Light it button on the fireworks. The player's character walks over, and the last step of the action lands here.
/// </summary>
internal static class LightButton
{
    public const int Id = 998900;
    public const string IconFile = "light.png";

    private static readonly FurnitureButton Button = new(Id, "NewYearsPartyLight", Pieces.IconFolder + IconFile, Texts.LightIt, Texts.LightItTip, Texts.LightingIt);
    private static PatchKit? _hooks;

    /// <summary>Gets the furniture's instance id when its fuse is lit.</summary>
    public static Action<long> Lit { get; set; } = _ => { };

    private static (long Furniture, bool IsWaiting) _toEnd;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;
        hooks.Patch(typeof(LightButton), typeof(AE_OpenPlantPanel), "Run", prefix: nameof(Pressed), consequence: "the Light it button on fireworks does nothing");
    }

    public static bool Write(ConfigManager config) => Button.Write(config);

    /// <summary>The action has no end of its own. The game is still inside its step when the press lands, so it ends a frame later.</summary>
    public static void Tick()
    {
        if (!_toEnd.IsWaiting) return;

        var furniture = _toEnd.Furniture;

        _toEnd = default;
        FurnitureButton.EndAction(Id, furniture);
    }

    private static bool Pressed(EffectBtArgs __0, ref bool __result)
    {
        try
        {
            if (__0 == null) return true;

            var run = EffectBtArgsExtension.GetAttackerAndTarget(__0);

            if (run.Item4?.ID != Id) return true;

            __result = true;

            if (run.Item1 is not { } character || run.Item2 is not { } furniture) return false;

            // A companion or a friend's character can light it too. Only the player's own action is ended.
            Lit(furniture.InstanceId);

            if (character.InstanceId == GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetLeadingRoleId()) _toEnd = (furniture.InstanceId, true);

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("lighting a firework", ex);

            return true;
        }
    }
}
