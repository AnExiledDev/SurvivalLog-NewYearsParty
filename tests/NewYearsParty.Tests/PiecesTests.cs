using NewYearsParty.Core;
using Xunit;

namespace NewYearsParty.Tests;

/// <summary>Every piece in the list has its files in the DLL, and its numbers stay in the ranges this mod has to itself.</summary>
public class PiecesTests
{
    private static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");

    [Fact]
    public void Every_piece_has_a_model_that_reads_and_an_icon()
    {
        Assert.All(Pieces.All, look =>
        {
            var model = PieceFile.Read(File.ReadAllBytes(Path.Combine(Assets, look.ModelFile)));

            Assert.InRange(model.TriangleCount, 12, 46000);
            Assert.True(File.Exists(Path.Combine(Assets, look.IconFile)), look.IconFile);
        });
    }

    [Fact]
    public void Every_furniture_look_has_a_model_that_reads() =>
        Assert.All(Looks.All, look =>
        {
            var model = PieceFile.Read(File.ReadAllBytes(Path.Combine(Assets, look.ModelFile)));

            // A hanging picture only gets a new picture. Everything else also gets ornaments.
            Assert.True(model.Meshes.Count + model.Pictures.Count > 0, look.ModelFile);
        });

    [Fact]
    public void Every_wallpaper_and_floor_has_its_picture_and_icon()
    {
        Assert.All(Papers.All, paper =>
        {
            Assert.True(File.Exists(Path.Combine(Assets, paper.PictureFile)), paper.PictureFile);
            Assert.True(File.Exists(Path.Combine(Assets, paper.IconFile)), paper.IconFile);
        });
    }

    // A saved home knows its pieces by these numbers, and other mods have the numbers around them.
    [Fact]
    public void Ids_are_unique_and_in_this_mods_ranges()
    {
        Assert.Equal(Pieces.All.Count, Pieces.All.Select(look => look.Furniture).Distinct().Count());
        Assert.All(Pieces.All, look => Assert.InRange(look.Furniture, 998000, 998899));
        Assert.Equal(Papers.All.Count, Papers.All.Select(paper => paper.StyleId).Distinct().Count());

        // The game only takes wallpapers of mods in these two ranges.
        Assert.All(Papers.All, paper => Assert.InRange(paper.StyleId, 740000, 749999));
        Assert.All(Papers.All, paper => Assert.InRange(paper.ItemId, 500000, 539999));
    }

    /// <summary>One flat color packs into about 2 KB, and washes the red paper out to pale pink.</summary>
    [Theory]
    [InlineData("lantern_0")]
    [InlineData("lantern_1")]
    [InlineData("lantern_2")]
    [InlineData("lanternrow_0")]
    public void A_lantern_glows_in_the_colors_of_its_paper(string name)
    {
        var model = PieceFile.Read(File.ReadAllBytes(Path.Combine(Assets, name + ".piece")));

        Assert.True(model.Pictures["glow"].Length > 10_000, $"{name} has a glow of {model.Pictures["glow"].Length} bytes");
    }

    // The mirror ball turns round its middle. Without the moving part it would hang still.
    [Fact]
    public void Only_the_mirror_balls_have_a_part_that_moves()
    {
        foreach (var look in Pieces.All)
        {
            var model = PieceFile.Read(File.ReadAllBytes(Path.Combine(Assets, look.ModelFile)));

            Assert.Equal(look.Kind.Key == "disco", model.Meshes.Any(mesh => mesh.Moves));
        }
    }

    [Theory]
    [InlineData("20001:4, 20004:2", 100, "20001:4, 20004:2")]
    [InlineData("20001:4, 20004:2", 50, "20001:2, 20004:1")]
    [InlineData("20001:1", 10, "20001:1")]
    public void The_price_setting_scales_the_scraps_and_never_makes_a_piece_free(string materials, int percent, string expected) =>
        Assert.Equal(expected, Cost.Of(materials, percent));

    [Theory]
    [InlineData(7, 2, 3)]
    [InlineData(1, 2, 0)]
    [InlineData(0, 0, Papers.FreeCount)]
    public void Scraps_pay_for_wallpaper_and_a_price_of_0_is_free(int scraps, int price, int count) =>
        Assert.Equal(count, Papers.CountFor(scraps, price));
}
