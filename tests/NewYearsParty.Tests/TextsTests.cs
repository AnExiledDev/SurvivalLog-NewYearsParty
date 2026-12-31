using ExiledToolkit.Kit;
using NewYearsParty.Core;
using Xunit;

namespace NewYearsParty.Tests;

public sealed class TextsTests
{
    // A line with its Chinese missing, or a {0} only one language has, shows the player a broken sentence.
    [Fact]
    public void Every_line_has_both_languages_with_the_same_slots()
    {
        Assert.NotEmpty(TextsCheck.Collect(typeof(Texts)));
        Assert.Empty(TextsCheck.Problems(typeof(Texts)));
        Assert.Empty(TextsCheck.Problems(typeof(Pieces)));
    }

    [Fact]
    public void Every_piece_and_paper_has_a_name_in_both_languages()
    {
        var names = Pieces.Kinds.SelectMany(kind => kind.Versions.Append(kind.Name).Append(kind.Description)).Concat(Papers.All.Select(paper => paper.Name)).Concat(Looks.Themes.Select(theme => theme.Name));

        Assert.All(names, name =>
        {
            Assert.False(string.IsNullOrWhiteSpace(name.En));
            Assert.Contains(name.Zh, letter => letter > 0x2e80 || char.IsDigit(letter));
        });
    }
}
