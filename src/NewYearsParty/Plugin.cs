using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using HarmonyLib;
using DecorTab = HomeDecor.Core.DecorTab;
using GuestPiece = HomeDecor.Core.GuestPiece;
using GuestPieces = HomeDecor.Core.GuestPieces;
using NewYearsParty.Adapters;
using NewYearsParty.Core;

namespace NewYearsParty;

[BepInPlugin(Guid, "New Year's Party", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
[BepInDependency(HomeDecorGuid, HomeDecorVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.newyearsparty";
    internal const string Version = "0.1.3";

    /// <summary>Exiled's Toolkit: live settings and safe reads of the game.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.56.0";

    /// <summary>Home Decor puts the pieces on its decoration screen, places them and keeps them safe in saves.</summary>
    private const string HomeDecorGuid = "com.dev.survivallog.homedecor";
    private const string HomeDecorVersion = ">=0.5.1";

    public override void Load()
    {
        var hooks = new PatchKit(new Harmony(Guid), Warn);

        void Info(string message) => Log.LogInfo(message);
        void Error(string message) => Log.LogError(message);

        BindPrices();
        BindShow();
        BindUninstall();

        TableWakes.Apply(hooks);
        PieceModel.Apply(hooks, Info);
        PaperModel.Apply(hooks, Info);
        PaperShop.Apply(hooks);
        LightButton.Apply(hooks);
        FurnitureLooks.Apply(hooks, Error);
        UninstallPrep.Apply(hooks, Info);
        PartyRigs.Apply(hooks, Error);

        var tables = new PieceTables(Info);
        var isIconPlaced = false;

        LightButton.Lit = PartyRigs.Light;
        PieceTicker.Log = Error;
        PieceTicker.Check = now =>
        {
            // The icons' folder is only known once the game runs.
            if (!isIconPlaced)
            {
                isIconPlaced = true;
                PieceIcon.Place();
            }

            PieceIcon.Report(Info);
            tables.Tick(now);
            LightButton.Tick();
            UninstallPrep.Tick();
        };
        PieceTicker.Late = PartyRigs.Animate;
        AddComponent<PieceTicker>();
        Log.LogInfo($"New Year's Party {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    private void BindPrices()
    {
        var percent = Number("Prices", "CostPercent", 100, Cost.LeastPercent, Cost.MostPercent,
            "What this mod's decorations cost in scraps, as a percent. 50 is half price and 200 is double. Each scrap in the price stays between 1 and 99.",
            "本模组的装饰品需要多少废料，按百分比计。50 是半价，200 是双倍。每种废料最少 1 个，最多 99 个。");
        var wall = Number("Prices", "WallpaperScraps", 2, 0, 99,
            "How much Scrap Paper each wall costs when you put up one of this mod's wallpapers. 0 makes them free.",
            "贴本模组的墙纸时，每面墙需要多少个纸片。0 表示免费。");
        var floor = Number("Prices", "FloorScraps", 2, 0, 99,
            "How many Wood Chips each floor costs when you lay one of this mod's floors. 0 makes them free.",
            "铺本模组的地板时，每块地板需要多少个木片。0 表示免费。");

        LiveSettings.Watch(percent, value => GuestPieces.Put(Pieces.Mod, Pieces.All.Select(piece => Guest(piece, value))));
        LiveSettings.Watch(() =>
        {
            Options.WallScraps = wall.Value;
            Options.FloorScraps = floor.Value;
            TableWakes.Wake();
        }, wall, floor);
    }

    private static GuestPiece Guest(PieceLook piece, int percent) =>
        new(piece.Furniture, piece.Part, piece.ResName, piece.WebIcon, piece.Kind.Name, piece.Version, DecorTab.NewYear, piece.Kind.Spot, Cost.Of(piece.Kind.Materials, percent))
        {
            Description = piece.Kind.Description,
            Buttons = Pieces.IsFirework(piece.Kind) ? new[] { LightButton.Id } : Array.Empty<int>(),
        };

    private void BindShow()
    {
        var fountain = Number("Fireworks", "FountainSeconds", 24, 8, 120,
            "How many seconds a fountain burns once you light it.",
            "喷花烟花点燃后燃烧多少秒。");
        var sparkler = Number("Fireworks", "SparklerSeconds", 40, 10, 300,
            "How many seconds the sparklers burn once you light them. People nearby wave theirs for as long.",
            "仙女棒点燃后燃烧多少秒。附近的人也会挥舞同样长的时间。");
        var sparks = Number("Fireworks", "SparkPercent", 100, 10, 100,
            "How many sparks the fireworks draw, as a percent. Lower it if the game slows down while they burn.",
            "烟花画出多少火花，按百分比计。放烟花时游戏变卡，可以调低。");
        var volume = Number("Fireworks", "Volume", 60, 0, 100,
            "How loud the fireworks are, as a percent. The game's sound effects volume changes them too. 0 is silent.",
            "烟花的音量，按百分比计。也会受游戏音效音量影响。0 为静音。");
        var wave = Config.Bind("Sparklers", "PeopleWave", true,
            "People at home who stand near lit sparklers wave sparklers of their own. It is only for show and does not interrupt what they are doing.\n" +
            "家里的人站在点燃的仙女棒附近时，会拿起自己的仙女棒挥舞。只是动作效果，不会打断他们正在做的事。");
        var meters = Number("Sparklers", "WaveMeters", 6, 1, 20,
            "How close people have to be to lit sparklers to join in, in meters.",
            "离点燃的仙女棒多近的人会一起挥舞，单位是米。");
        var ball = Number("MirrorBall", "LightPercent", 100, 0, 200,
            "How bright the spots of light from the mirror ball are, as a percent. 0 turns them off.",
            "镜面球投出的光点有多亮，按百分比计。0 为关闭。");
        var looks = Config.Bind("FurnitureLooks", "Enabled", true,
            "Adds two New Year looks for 16 kinds of furniture to the Renovation tab of Planning Mode. They are free. Turning this off puts the furniture in your home back to its normal look.\n" +
            "在规划模式的「装修」页签里，为 16 种家具添加两套新年外观，免费使用。关掉此项后，家里的家具会恢复原来的外观。");

        LiveSettings.Watch(() =>
        {
            Options.FountainSeconds = fountain.Value;
            Options.SparklerSeconds = sparkler.Value;
            Options.SparkShare = sparks.Value / 100f;
            Options.Volume = volume.Value / 100f;
            Options.PeopleWave = wave.Value;
            Options.WaveMeters = meters.Value;
            Options.BallLight = ball.Value / 100f;
        }, fountain, sparkler, sparks, volume, wave, meters, ball);

        LiveSettings.Watch(looks, isOn =>
        {
            Options.HasLooks = isOn;

            if (!isOn) UninstallPrep.TakeOffLooks();
        });
    }

    private void BindUninstall()
    {
        var prep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove New Year's Party, then load your save. This mod's wallpapers, floors and furniture looks go back to normal. Decorations you placed are saved as the game's Yoga Mats and Collage Photo Frames, so they are already safe. Then save the game, quit, and remove NewYearsParty.dll. LogOutput.log lists what was changed. Turning this off again does not bring the wallpapers, floors and looks back.\n" +
            "移除新年派对模组之前请先打开此项，然后读取存档。本模组的墙纸、地板和家具外观会恢复原样。摆好的装饰品本来就按游戏里的瑜伽垫和拼贴相框保存，不受影响。然后存档、退出游戏，再删除 NewYearsParty.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，墙纸、地板和外观也不会变回来。");

        LiveSettings.Watch(prep, isOn =>
        {
            Options.IsUninstalling = isOn;
            UninstallPrep.Changed();
        });
    }

    private ConfigEntry<int> Number(string section, string key, int normal, int least, int most, string english, string chinese) =>
        Config.Bind(section, key, normal, new ConfigDescription(english + "\n" + chinese, new AcceptableValueRange<int>(least, most)));
}
