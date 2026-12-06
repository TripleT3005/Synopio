using System.Text;
using Synopio.Engine.Comparison;
using Synopio.Engine.Documents;
using Synopio.Engine.Text;

namespace Synopio.Engine.Tests;

public class MarkdownDocumentReaderTests
{
    // Helpers
    private static List<string> Lines(string markdown) => [.. MarkdownDocumentReader.Parse(markdown).Select(line => line.Text)];

    private static SourceDocument Read(IDocumentReader reader, string fileName, string content)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        return reader.Read(stream, fileName, string.Empty);
    }

    // Tests
    [Fact]
    public void InlineMarkupIsRemoved()
    {
        var lines = Lines("Die **Leihfrist** beträgt *vier* Wochen, siehe [§ 6](gebuehren.md), `Ausweis` &amp; <https://example.org> \\*.");

        Assert.Equal(["Die Leihfrist beträgt vier Wochen, siehe § 6, Ausweis & https://example.org *."], lines);
    }

    [Fact]
    public void BlocksBecomeParagraphs()
    {
        var lines = Lines("# § 1 Geltungsbereich #\n\nErste Zeile\nim selben Absatz.\n\nZweiter Abschnitt\n=================\n\n> (1) Zitierter Absatz\n\n---\n");

        Assert.Equal(["§ 1 Geltungsbereich", "Erste Zeile im selben Absatz.", "Zweiter Abschnitt", "(1) Zitierter Absatz"], lines);
        Assert.All(MarkdownDocumentReader.Parse("A\n\nB"), line => Assert.True(line.StartsParagraph));
    }

    [Fact]
    public void ListsKeepTheirNumbers()
    {
        var lines = Lines("3. Drei\n4. Vier\n   - Unterpunkt\n\n1) Klammer\n\n* Punkt\n");

        Assert.Equal(["3. Drei", "4. Vier", "• Unterpunkt", "1) Klammer", "• Punkt"], lines);
    }

    [Fact]
    public void NestedInlinesKeepTheirOrder()
    {
        var lines = Lines("A ***b [c *d* e](x.md) f*** g **h *i `j`* k** l");

        Assert.Equal(["A b c d e f g h i j k l"], lines);
    }

    [Fact]
    public void DeeplyNestedEmphasisDoesNotOverflowTheStack()
    {
        var stars = new string('*', 20000);

        var lines = Lines(stars + "a" + stars);

        Assert.Equal(["a"], lines);
    }

    [Fact]
    public void TablesCodeFrontMatterAndHtmlAreHandled()
    {
        var lines = Lines("---\ntitle: Satzung\n---\n\n| Medium | Frist |\n|---|---|\n| Buch | 4 Wochen |\n\n```\nZeile 1\nZeile 2\n```\n\n<!-- Kommentar -->\n");

        Assert.Equal(["Medium", "Frist", "Buch", "4 Wochen", "Zeile 1", "Zeile 2"], lines);
    }

    [Fact]
    public void MarkdownMatchesTheSameTextWithoutMarkup()
    {
        var markdown = Read(new MarkdownDocumentReader(), "a.md", "## § 4 Ausleihe\n\n(1) Bücher werden für **vier Wochen** ausgeliehen, siehe [Gebühren](#gebuehren).\n\n1. Erstens\n2. Zweitens\n");
        var text = Read(new TextDocumentReader(), "a.txt", "§ 4 Ausleihe\n\n(1) Bücher werden für vier Wochen ausgeliehen, siehe Gebühren.\n\n1. Erstens\n2. Zweitens\n");

        var synopsis = SynopsisBuilder.Compare(
            TextPreparer.Prepare(markdown, new PreparationOptions(), text),
            TextPreparer.Prepare(text, new PreparationOptions(), markdown),
            new ComparisonOptions());

        Assert.All(synopsis.Rows, row => Assert.False(row.HasChanges));
    }
}
