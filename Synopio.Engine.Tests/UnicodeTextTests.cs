using Synopio.Engine.Comparison;
using Synopio.Engine.Documents;
using Synopio.Engine.Text;

namespace Synopio.Engine.Tests;

public class UnicodeTextTests
{
    // Constants
    private const string Emoji = "😀";

    // Tests
    // The cases stay in the code: test discovery serializes [InlineData] and garbles lone surrogates.
    [Fact]
    public void LoneSurrogatesAreRemovedAndPairsKept()
    {
        (string Text, string Expected)[] cases =
        [
            ("Frist \uD800 endet", "Frist  endet"),
            ("Frist \uDC00 endet", "Frist  endet"),
            ("Ende\uD800", "Ende"),
            ("\uDC00\uD800Anfang", "Anfang"),
            ("Frist " + Emoji + " endet", "Frist " + Emoji + " endet"),
            ("Frist endet", "Frist endet"),
        ];

        foreach (var (text, expected) in cases)
        {
            Assert.Equal(expected, UnicodeText.WithoutLoneSurrogates(text));
        }
    }

    [Fact]
    public void TextWithoutSurrogatesIsReturnedAsIs()
    {
        const string text = "§ 1 Die Frist beträgt drei Monate.";

        Assert.Same(text, UnicodeText.WithoutLoneSurrogates(text));
    }

    [Fact]
    public void ComparisonAcceptsLoneSurrogates()
    {
        var synopsis = SynopsisBuilder.Compare(
            [new Paragraph("§ 1 Die Frist \uD800beträgt drei Monate.", 1)],
            [new Paragraph("§ 1 Die Frist beträgt sechs Monate.\uDC00", 1)],
            new ComparisonOptions());

        var row = Assert.Single(synopsis.Rows);
        Assert.Equal(RowKind.Modified, row.Kind);
    }

    [Fact]
    public void PreparationRemovesLoneSurrogates()
    {
        var document = new SourceDocument
        {
            FileName = "test.txt",
            Sha256 = string.Empty,
            HasLayout = false,
            Lines = [new SourceLine("Die Frist \uD800beträgt drei Monate.", 1)],
        };

        var paragraph = Assert.Single(TextPreparer.Prepare(document, new PreparationOptions()));
        Assert.Equal("Die Frist beträgt drei Monate.", paragraph.Text);
    }
}
