using ExiledToolkit.Kit;
using NewYearsParty.Core;
using Xunit;

namespace NewYearsParty.Tests;

public sealed class TranslationTests
{
    [Fact]
    public void Every_line_is_translated_in_every_language_the_mod_comes_in()
    {
        var problems = TranslationCheck.Problems(typeof(TranslationTests).Assembly, "NewYearsParty", typeof(Texts));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // The check above only reads the Texts class. The names of the pieces and papers are in lists of their own.
    [Fact]
    public void Every_piece_and_paper_is_translated_in_all_five_languages()
    {
        var files = TranslationFile.In(typeof(TranslationTests).Assembly, "NewYearsParty", TranslationSource.Mod);
        var lines = Pieces.Kinds.SelectMany(kind => kind.Versions.Append(kind.Name).Append(kind.Description)).Concat(Papers.All.Select(paper => paper.Name)).Select(line => line.En).ToArray();

        Assert.Equal(new[] { "es-ES", "fr-FR", "ja-JP", "ko-KR", "ru-RU" }, files.Select(file => file.Language).OrderBy(language => language, StringComparer.Ordinal));

        foreach (var file in files)
        {
            var translated = file.Entries.Where(entry => entry.Text.Length > 0).Select(entry => entry.En).ToHashSet(StringComparer.Ordinal);

            Assert.Empty(lines.Where(line => !translated.Contains(line)).Select(line => file.Language + ": " + line));
        }
    }
}
