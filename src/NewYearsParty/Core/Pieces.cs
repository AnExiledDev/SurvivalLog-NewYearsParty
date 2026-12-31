using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;
using HomeDecor.Core;

namespace NewYearsParty.Core;

/// <summary>
/// One tile of the Decorate screen. Its versions, if it has any, are looks of the same piece, and each is a furniture
/// of its own with the next id.
/// </summary>
/// <param name="Shine">How strongly the glow picture shines. 0 for a piece with none.</param>
public sealed record PieceKind(int Id, string Key, DecorSpot Spot, float Shine, string Materials, Phrase Name, Phrase Description, params Phrase[] Versions);

/// <summary>One look of a piece: one furniture, one model and one icon.</summary>
public sealed record PieceLook(PieceKind Kind, int Style)
{
    public int Furniture => Kind.Id + Style;
    public string Part => $"{Kind.Key}_{Style}";
    public string ResName => "P_NewYear_" + Part;
    public string ModelFile => Part + ".piece";
    public string IconFile => Part + ".webp";
    public string WebIcon => Pieces.IconFolder + IconFile;
    public Phrase? Version => Kind.Versions.Length > 0 ? Kind.Versions[Style] : null;
    public string LogName => Version is { } version ? $"{Kind.Name.En} ({version.En})" : Kind.Name.En;
}

/// <summary>Every piece of the mod. The ids are in saves, so a piece keeps its number for good.</summary>
public static class Pieces
{
    public const string Mod = "New Year's Party";
    public const string IconFolder = "../../Res/Mods/NewYearsParty/";

    public static readonly IReadOnlyList<PieceKind> Kinds = new PieceKind[]
    {
        new(998000, "backdrop", DecorSpot.Floor, 0f, "20001:4, 20005:3", new Phrase("Photo Corner", "拍照角"), new Phrase("A backdrop for party photos.", "派对拍照用的背景。")),
        new(998010, "ball", DecorSpot.Floor, 0.07f, "20002:4, 20004:3", new Phrase("Midnight Ball", "午夜水晶球"), new Phrase("The ball that drops at midnight, on its own stand.", "跨年零点落下的水晶球，带支架。")),
        new(998020, "balloons2027", DecorSpot.Wall, 0f, "20003:3", new Phrase("2027 Foil Balloons", "2027铝箔气球"), new Phrase("Shiny balloons that spell out the year.", "拼成年份的闪亮气球。")),
        new(998030, "blossom", DecorSpot.Floor, 0f, "20005:2, 20002:2", new Phrase("Plum Blossom Vase", "梅花瓶"), new Phrase("Tall plum branches in a vase.", "高高的梅枝插在花瓶里。")),
        new(998040, "bucket", DecorSpot.Top, 0.068f, "20004:2, 20002:1", new Phrase("Champagne on Ice", "冰镇香槟"), new Phrase("A cold bottle in a bucket of ice.", "冰桶里镇着一瓶香槟。")),
        new(998050, "bunch", DecorSpot.Floor, 0f, "20003:3", new Phrase("Balloon Bunch", "气球束"), new Phrase("A bunch of balloons on ribbons.", "一束系着丝带的气球。")),
        new(998060, "bunting", DecorSpot.Wall, 0f, "20001:3", new Phrase("Letter Bunting", "字母挂旗"), new Phrase("A string of letters for the wall.", "挂在墙上的一串字母。"), new Phrase("Happy New Year", "新年快乐"), new Phrase("Hello 2027", "你好2027"), new Phrase("Cheers", "干杯"), new Phrase("Still Alive", "我还活着")),
        new(998070, "candybox", DecorSpot.Top, 0f, "20001:2, 20005:2", new Phrase("Candy Box and Tangerines", "糖果盒和橘子"), new Phrase("Sweets for visitors, with tangerines for luck.", "招待客人的糖果，配上讨吉利的橘子。")),
        new(998080, "clock", DecorSpot.Wall, 0f, "20004:2, 20005:2", new Phrase("Countdown Clock", "倒计时钟"), new Phrase("A big clock with the hands close to midnight.", "指针快到零点的大钟。")),
        new(998090, "couplets", DecorSpot.Wall, 0f, "20001:3", new Phrase("Spring Couplets", "春联"), new Phrase("Red paper with good wishes, to hang around a door.", "写着吉祥话的红纸，贴在门边。"), new Phrase("Good Fortune", "福运"), new Phrase("Safe Travels", "平安"), new Phrase("Year of the Goat", "羊年")),
        new(998100, "crackers", DecorSpot.Wall, 0f, "20001:3", new Phrase("Firecracker String", "鞭炮串"), new Phrase("A long string of red firecrackers. Only for show.", "长长一串红鞭炮，只作装饰。")),
        new(998110, "disco", DecorSpot.Ceiling, 0f, "20002:4, 20004:2", new Phrase("Mirror Ball", "镜面球"), new Phrase("Turns slowly and throws spots of light around the room.", "慢慢转动，把光点洒满房间。"), new Phrase("Party Colors", "派对彩光"), new Phrase("White Light", "白光"), new Phrase("Warm Gold", "暖金"), new Phrase("Ice Blue", "冰蓝")),
        new(998120, "dragon", DecorSpot.Wall, 0.7f, "20001:6, 20005:4", new Phrase("Festival Dragon", "舞龙"), new Phrase("A long dragon with a full mane, for the wall.", "鬃毛浓密的长龙，挂在墙上。")),
        new(998130, "dumplings", DecorSpot.Floor, 0f, "20005:6, 20001:2", new Phrase("Dumpling Table", "饺子桌"), new Phrase("A table set for wrapping and eating dumplings.", "摆好了，可以包饺子、吃饺子的桌子。")),
        new(998140, "envelopes", DecorSpot.Wall, 0f, "20001:3", new Phrase("Red Envelopes", "红包"), new Phrase("Red envelopes for luck.", "讨个好彩头的红包。"), new Phrase("On Strings", "挂串"), new Phrase("Wreath", "花环")),
        new(998150, "fan", DecorSpot.Wall, 0f, "20001:2, 20005:1", new Phrase("Painted Fan", "彩绘折扇"), new Phrase("An open paper fan with a painting on it.", "展开的彩绘纸扇。")),
        new(998160, "fans", DecorSpot.Wall, 0f, "20001:4", new Phrase("Paper Fan Wall", "纸扇花墙"), new Phrase("Round paper fans in party colors.", "派对配色的圆形纸扇花。")),
        new(998170, "firework", DecorSpot.Wall, 0f, "20004:3", new Phrase("Firework Wall Art", "烟花墙饰"), new Phrase("Metal bursts, like fireworks on the wall.", "像烟花一样绽开的金属墙饰。")),
        new(998180, "fountain", DecorSpot.Floor, 0f, "20001:3, 20004:1", new Phrase("Fountain", "喷花烟花"), new Phrase("Light it and it sprays sparks. You can light it again.", "点燃后喷出火花，可以反复点。"), new Phrase("Gold", "金色"), new Phrase("Silver", "银色"), new Phrase("Peacock", "孔雀蓝"), new Phrase("Red and Gold", "红金")),
        new(998190, "fringe", DecorSpot.Wall, 0f, "20003:3", new Phrase("Foil Fringe Curtain", "铝箔流苏帘"), new Phrase("A shiny curtain of thin foil strips.", "细细的铝箔条做成的闪亮帘子。")),
        new(998200, "fu", DecorSpot.Wall, 0f, "20001:2", new Phrase("Fortune Diamond", "福字"), new Phrase("The sign for good fortune.", "代表福气的福字。"), new Phrase("Upside Down", "倒福"), new Phrase("Upright", "正福"), new Phrase("Goat", "羊年福")),
        new(998210, "garland", DecorSpot.Floor, 0f, "20003:6", new Phrase("Balloon Arch", "气球拱门"), new Phrase("A big arch of balloons to walk under.", "可以从下面走过的大气球拱门。")),
        new(998220, "goat", DecorSpot.Top, 0f, "20002:2, 20001:1", new Phrase("Lucky Goat", "吉祥羊"), new Phrase("A small goat for the Year of the Goat.", "羊年的小羊摆件。")),
        new(998230, "hats", DecorSpot.Top, 0f, "20001:2", new Phrase("Party Hats and Horns", "派对帽和喇叭"), new Phrase("Paper hats and horns for the countdown.", "倒数时用的纸帽和喇叭。")),
        new(998240, "knot", DecorSpot.Wall, 0f, "20001:2", new Phrase("Lucky Knot", "中国结"), new Phrase("A red cord knot with a tassel.", "带流苏的红绳结。")),
        new(998250, "kumquat", DecorSpot.Floor, 0f, "20005:3, 20003:2", new Phrase("Kumquat Tree", "金桔树"), new Phrase("A potted tree full of small orange fruit.", "结满小金桔的盆栽。")),
        new(998260, "lantern", DecorSpot.Ceiling, 0.45f, "20001:3, 20005:1", new Phrase("Red Lantern", "红灯笼"), new Phrase("A round red lantern that glows.", "会发光的圆红灯笼。"), new Phrase("Fortune", "福"), new Phrase("Spring", "春"), new Phrase("Double Joy", "囍")),
        new(998270, "lanternrow", DecorSpot.Ceiling, 0.45f, "20001:5, 20005:2", new Phrase("Lantern Trio", "三联灯笼"), new Phrase("Three red lanterns in a row.", "一排三个红灯笼。")),
        new(998280, "lion", DecorSpot.Top, 0.7f, "20001:5, 20005:3", new Phrase("Lion Dance Head", "舞狮头"), new Phrase("A lion dance head with fur and a painted face.", "毛茸茸的彩绘舞狮头。")),
        new(998290, "luckcurtain", DecorSpot.Wall, 0f, "20001:4", new Phrase("Lucky Door Curtain", "吉祥门帘"), new Phrase("A curtain to hang in a doorway.", "挂在门口的帘子。"), new Phrase("Fortune", "福字"), new Phrase("Two Fish", "双鱼"), new Phrase("Beads and Coins", "珠串铜钱")),
        new(998300, "luckrug", DecorSpot.Flat, 0f, "20001:5", new Phrase("Lucky Rug", "吉祥地毯"), new Phrase("A red rug with a gold pattern.", "金色花纹的红地毯。"), new Phrase("Fortune", "福字"), new Phrase("Round Spring", "团圆春字"), new Phrase("Double Joy", "囍字")),
        new(998310, "moneytree", DecorSpot.Floor, 0f, "20004:4, 20005:2", new Phrase("Money Tree", "摇钱树"), new Phrase("A little tree with gold coins for leaves.", "叶子是金币的小树。")),
        new(998320, "papercut", DecorSpot.Wall, 0f, "20001:2", new Phrase("Paper Cut Window Art", "窗花"), new Phrase("Red paper cut into a fine pattern.", "剪出精细图案的红纸。"), new Phrase("Spring", "春"), new Phrase("Goat", "羊"), new Phrase("Flower", "花")),
        new(998330, "partytable", DecorSpot.Floor, 2.5f, "20005:6, 20002:2", new Phrase("Party Table", "派对桌"), new Phrase("Snacks and drinks for the whole home.", "招待全家的点心和饮料。")),
        new(998340, "poppers", DecorSpot.Flat, 0f, "20001:1", new Phrase("Confetti on the Floor", "满地彩纸"), new Phrase("What the floor looks like after midnight.", "零点过后地板的样子。")),
        new(998350, "rockets", DecorSpot.Floor, 0f, "20001:5, 20004:2", new Phrase("Rocket Box", "烟花箱"), new Phrase("Shoots rockets that burst in the sky. Best outdoors.", "发射升空绽放的烟花，最好放在户外。"), new Phrase("Full Show", "完整表演"), new Phrase("Gold Willow", "金柳"), new Phrase("Lunar Red", "新春红")),
        new(998360, "sparklers", DecorSpot.Top, 0f, "20004:2, 20001:1", new Phrase("Sparklers", "仙女棒"), new Phrase("Light them and people nearby wave sparklers too.", "点燃后，附近的人也会挥起仙女棒。"), new Phrase("In a Jar", "罐装"), new Phrase("Heart", "爱心"), new Phrase("Star", "星星"), new Phrase("2027", "2027")),
        new(998370, "streamers", DecorSpot.Ceiling, 0f, "20001:3", new Phrase("Ceiling Streamers", "天花板彩带"), new Phrase("Paper streamers across the ceiling.", "横挂在天花板上的纸彩带。")),
        new(998380, "tower", DecorSpot.Top, 0.068f, "20002:5", new Phrase("Champagne Tower", "香槟塔"), new Phrase("Glasses stacked up and filled to the top.", "层层叠起、倒得满满的酒杯。")),
        new(998390, "wishes", DecorSpot.Wall, 0f, "20001:3, 20005:2", new Phrase("Resolutions Board", "新年心愿板"), new Phrase("Plans for the new year, pinned to a board.", "钉在板上的新年计划。"), new Phrase("Survivor", "幸存者"), new Phrase("Homebody", "宅家派")),
        new(998400, "wreath", DecorSpot.Wall, 0f, "20002:3, 20003:1", new Phrase("Bauble Wreath", "彩球花环"), new Phrase("A wreath of shiny balls.", "闪亮彩球做的花环。")),
    };

    public static readonly IReadOnlyList<PieceLook> All = Kinds.SelectMany(kind => Enumerable.Range(0, System.Math.Max(1, kind.Versions.Length)).Select(style => new PieceLook(kind, style))).ToArray();

    private static readonly Dictionary<int, PieceLook> ByFurniture = All.ToDictionary(look => look.Furniture);

    public static PieceLook? Of(int furniture) => ByFurniture.GetValueOrDefault(furniture);

    /// <summary>The pieces with a Light it button.</summary>
    public static bool IsFirework(PieceKind kind) => kind.Key is "fountain" or "rockets" or "sparklers";
}
