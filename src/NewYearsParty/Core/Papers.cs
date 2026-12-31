using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace NewYearsParty.Core;

/// <summary>What the game calls the two kinds in its table: 1 is a wall and 2 is a floor.</summary>
public enum PaperKind
{
    Wall = 1,
    Floor = 2,
}

/// <summary>A wallpaper or a floor for the game's renovation screen.</summary>
public sealed record Paper(int Number, PaperKind Kind, string Key, float Smoothness, Phrase Name, bool IsWood = false)
{
    // The game takes styles from mods only in 740000 to 749999, and their items only in 500000 to 539999.
    public int StyleId => 748000 + Number;
    public int ItemId => 538000 + Number;

    private string File => (Kind == PaperKind.Wall ? "wall_" : "floor_") + Key;
    public string PictureFile => File + ".jpg";
    public string IconFile => File + "_icon.png";
    public string WebIcon => Pieces.IconFolder + IconFile;
    public string NameKey => "NewYearsParty_" + File;

    /// <summary>The game asks its own mod cache for a path that starts like this, and <c>PaperModel</c> answers.</summary>
    public string MaterialPath => "mod:newyear/NewYear_" + File;
}

/// <summary>Every wallpaper and floor. The ids are in saves, so each keeps its number for good.</summary>
public static class Papers
{
    /// <summary>What the game itself answers while its free build cheat is on.</summary>
    public const int FreeCount = 5;

    public static readonly IReadOnlyList<Paper> All = new Paper[]
    {
        new(0, PaperKind.Wall, "fireworks", 0.15f, new Phrase("Midnight Fireworks Wallpaper", "午夜烟花墙纸")),
        new(1, PaperKind.Wall, "stars", 0.35f, new Phrase("Gold Stars Wallpaper", "金色星星墙纸")),
        new(2, PaperKind.Wall, "stripes", 0.15f, new Phrase("Party Stripes Wallpaper", "派对条纹墙纸")),
        new(3, PaperKind.Wall, "confetti", 0.15f, new Phrase("Confetti Wallpaper", "彩纸屑墙纸")),
        new(4, PaperKind.Wall, "clocks", 0.15f, new Phrase("Countdown Clocks Wallpaper", "倒计时钟墙纸")),
        new(5, PaperKind.Wall, "deco", 0.35f, new Phrase("Gold Fans Wallpaper", "金色扇纹墙纸")),
        new(6, PaperKind.Wall, "clouds", 0.15f, new Phrase("Lucky Clouds Wallpaper", "祥云墙纸")),
        new(7, PaperKind.Wall, "lanterns", 0.15f, new Phrase("Red Lanterns Wallpaper", "红灯笼墙纸")),
        new(8, PaperKind.Wall, "blossom", 0.15f, new Phrase("Plum Blossom Wallpaper", "梅花墙纸")),
        new(9, PaperKind.Wall, "luck", 0.15f, new Phrase("Fortune Wallpaper", "福字墙纸")),
        new(10, PaperKind.Wall, "coins", 0.15f, new Phrase("Lucky Coins Wallpaper", "铜钱墙纸")),
        new(11, PaperKind.Wall, "fish", 0.15f, new Phrase("Lucky Fish Wallpaper", "锦鲤墙纸")),
        new(12, PaperKind.Floor, "decotile", 0.55f, new Phrase("Gold Fan Tile", "金扇瓷砖")),
        new(13, PaperKind.Floor, "startile", 0.5f, new Phrase("Star Tile", "星星瓷砖")),
        new(14, PaperKind.Floor, "marble", 0.6f, new Phrase("Black and Gold Marble", "黑金大理石")),
        new(15, PaperKind.Floor, "terrazzo", 0.5f, new Phrase("Confetti Terrazzo", "彩屑水磨石")),
        new(16, PaperKind.Floor, "fretcarpet", 0.05f, new Phrase("Red Fret Carpet", "回纹红地毯")),
        new(17, PaperKind.Floor, "peony", 0.05f, new Phrase("Peony Carpet", "牡丹地毯")),
        new(18, PaperKind.Floor, "redwood", 0.4f, new Phrase("Red Wood", "红木地板"), IsWood: true),
        new(19, PaperKind.Floor, "jade", 0.55f, new Phrase("Jade Tile", "玉石瓷砖")),
    };

    private static readonly Dictionary<int, Paper> ByItem = All.ToDictionary(paper => paper.ItemId);
    private static readonly Dictionary<int, Paper> ByStyle = All.ToDictionary(paper => paper.StyleId);

    public static Paper? OfItem(int item) => ByItem.GetValueOrDefault(item);
    public static Paper? OfStyle(int style) => ByStyle.GetValueOrDefault(style);

    /// <summary>How many walls or floors the scraps pay for. A price of 0 is free.</summary>
    public static int CountFor(int scraps, int price) => price <= 0 ? FreeCount : scraps / price;
}
