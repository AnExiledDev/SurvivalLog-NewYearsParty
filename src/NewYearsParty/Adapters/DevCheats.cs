using System.ComponentModel;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using NewYearsParty.Core;

namespace NewYearsParty.Adapters;

/// <summary>
/// Test buttons for Cheat Menu's Mod tests tab. Cheat Menu finds this class by its name, so neither mod needs the other.
/// </summary>
public static class DevCheats
{
    private const string NotInGame = "load a save first";

    [DisplayName("Light every firework\n点燃所有烟花")]
    [Description("Lights every fountain, rocket box and sparkler piece you have put down, all at once.\n把已摆放的所有喷花烟花、烟花箱和仙女棒同时点燃。")]
    public static string LightAll()
    {
        if (GameSingleton.Existing<BattleLogicWorld>()?._AgentManager is not { } agents) return NotInGame;

        var before = PartyRigs.BurningCount;

        var placed = agents.GetAllFurnitures();

        for (var i = 0; i < placed.Count; i++)
            if (Pieces.Of(placed[i].AgentConfigId) is { } look && Pieces.IsFirework(look.Kind)) PartyRigs.Light(placed[i].InstanceId);

        return $"lit {PartyRigs.BurningCount - before}, {PartyRigs.BurningCount} burn now";
    }

    [DisplayName("Show what the mod added\n查看模组内容")]
    [Description("Counts the pieces, wallpapers and floors in the game's lists, and the effects running now.\n统计游戏里已加入的装饰、墙纸和地板，以及正在播放的特效。")]
    public static string ShowState()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var furniture = config?._Config_Furniture_Dict;

        if (config == null || furniture == null) return NotInGame;

        var looks = Pieces.All.Select(look => look.Furniture).ToArray();
        var papers = Papers.All.Count(paper => config.ModFindRenovationStyle(paper.StyleId) != null);

        return $"{looks.Count(furniture.ContainsKey)} of {looks.Length} pieces, {papers} of {Papers.All.Count} wallpapers and floors, {PartyRigs.BallCount} mirror balls, {PartyRigs.BurningCount} fireworks burning";
    }
}
