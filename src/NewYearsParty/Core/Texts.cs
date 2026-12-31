using ExiledToolkit.Kit;

namespace NewYearsParty.Core;

/// <summary>The lines the player reads that do not belong to one piece.</summary>
public static class Texts
{
    public static readonly Phrase LightIt = new("Light it", "点燃");
    public static readonly Phrase LightItTip = new("Set it off. You can light it again as often as you like.", "点燃它，想点多少次都可以。");
    public static readonly Phrase LightingIt = new("Lighting it", "正在点燃");
    public static readonly Phrase PaperUse = new("Put it up in the Renovation tab of Planning Mode. It is paid for in scraps.", "在规划模式的「装修」页签中使用，用废料支付。");
    public static readonly Phrase WallPrice = new("Each wall costs {0} Scrap Paper", "每面墙需要 {0} 个纸片");
    public static readonly Phrase FloorPrice = new("Each floor costs {0} Wood Chips", "每块地板需要 {0} 个木片");
    public static readonly Phrase Midnight = new("Midnight", "午夜");
    public static readonly Phrase Lunar = new("Chinese New Year", "春节");
}
