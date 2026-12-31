using System;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using Il2CppInterop.Runtime.InteropTypes;
using NewYearsParty.Core;

namespace NewYearsParty.Adapters;

/// <summary>
/// Adds the wallpaper, the floors and the Light it button to the game's tables once they are loaded, and again when the
/// game loads a table afresh or a price changes (see <see cref="TableWakes"/>). Home Decor adds the furniture. Each
/// wallpaper also needs an item, which only gives the Renovation tab its name and picture: no bag ever holds one.
/// </summary>
internal sealed class PieceTables
{
    private const double RetrySeconds = 1;
    private const int StockPaperItem = 20901;
    private const int WoodStep = 1;
    private const int OtherStep = 2;

    private readonly Action<string> _log;
    private readonly WakeGate _gate = new(RetrySeconds);
    private readonly IntPtr[] _seen = new IntPtr[7];
    private readonly IntPtr[] _applied = new IntPtr[7];
    private (int Wall, int Floor) _prices;

    public PieceTables(Action<string> log) => _log = log;

    public void Tick(double now)
    {
        // With a hook missing, every second counts as a wake, since nothing else says the tables changed. Otherwise
        // this only retries while the tables are not loaded yet, and stops once a pass finds its rows in place.
        if (!_gate.IsDue(now, TableWakes.IsPolling ? (int)now : TableWakes.Count)) return;

        var config = GameSingleton.Existing<ConfigManager>();
        var text = GameText.Of(config);

        if (config?._Config_Item_Dict is not { Count: > 0 } items || config._Config_RenovationStyle_Dict is not { Count: > 0 } || text == null) return;

        var (english, chinese, pack) = text.Pointers;

        _seen[0] = items.Pointer;
        _seen[1] = config._Config_RenovationStyle_Dict.Pointer;
        _seen[2] = Pointer(config._Config_FurnitureFunc_Dict);
        _seen[3] = Pointer(config._Config_Action_Dict);
        (_seen[4], _seen[5], _seen[6]) = (english, chinese, pack);

        var prices = (Options.WallScraps, Options.FloorScraps);

        // A pass that finds everything as it left it is done until the next wake.
        if (_prices == prices && _seen.AsSpan().SequenceEqual(_applied))
        {
            _gate.Done();

            return;
        }

        _seen.CopyTo(_applied, 0);
        _prices = prices;

        if (!LightButton.Write(config)) _log("the Light it button could not be added, so the fireworks cannot be lit");

        WritePapers(config, text);
    }

    private void WritePapers(ConfigManager config, GameText text)
    {
        var items = config._Config_Item_Dict;

        if (!items.ContainsKey(StockPaperItem) || items[StockPaperItem] is not { } stock)
        {
            _log($"item {StockPaperItem} is missing, so there is no new wallpaper");

            return;
        }

        const string use = "NewYearsParty_PaperUse";
        var added = 0;

        text.Write(use, Texts.PaperUse);

        foreach (var paper in Papers.All)
        {
            var price = paper.NameKey + "_Price";

            text.Write(paper.NameKey, paper.Name);
            text.Write(price, (paper.Kind == PaperKind.Wall ? Texts.WallPrice : Texts.FloorPrice).With(Options.ScrapsFor(paper).ToString()));

            var item = new Config_Item();

            RowFields.CopyAll(stock, item);
            item._ID_k__BackingField = paper.ItemId;
            item._ItemName_k__BackingField = paper.NameKey;
            item._ItemName_Local_k__BackingField = paper.Name.Zh;
            item._ItemDes1_k__BackingField = use;
            item._ItemDes1_Local_k__BackingField = Texts.PaperUse.Zh;
            item._ItemDes2_k__BackingField = use;
            item._ItemDes2_Local_k__BackingField = Texts.PaperUse.Zh;
            item._WebIcon_k__BackingField = paper.WebIcon;
            item._InCodex_k__BackingField = false;
            item._UseAction_k__BackingField = 0;
            items[paper.ItemId] = item;

            var style = new Config_RenovationStyle();

            style._ID_k__BackingField = paper.StyleId;
            style._Remark_k__BackingField = paper.Name.En;
            style._Category_k__BackingField = (int)paper.Kind;
            style._ItemId_k__BackingField = paper.ItemId;
            style._MaterialPath_k__BackingField = paper.MaterialPath;
            style._FootstepSurface_k__BackingField = paper.Kind == PaperKind.Wall ? 0 : paper.IsWood ? WoodStep : OtherStep;
            style._SourceText_k__BackingField = price;
            style._SourceText_Local_k__BackingField = "";

            if (config.ModPutRenovationStyle(style)) added++;
            else _log($"the game did not take {paper.Name.En}");
        }

        Claims.AddedRows(Plugin.Guid, nameof(Config_Item), Array.ConvertAll(ToArray(), paper => paper.ItemId));
        Claims.AddedRows(Plugin.Guid, nameof(Config_RenovationStyle), Array.ConvertAll(ToArray(), paper => paper.StyleId));
        _log($"{added} of {Papers.All.Count} wallpapers and floors added");

        static Paper[] ToArray() => System.Linq.Enumerable.ToArray(Papers.All);
    }

    private static IntPtr Pointer(Il2CppObjectBase? table) => table?.Pointer ?? IntPtr.Zero;
}
