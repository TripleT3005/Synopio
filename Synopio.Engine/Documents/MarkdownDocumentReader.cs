using System.Globalization;
using System.Text;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Synopio.Engine.Documents;

public sealed class MarkdownDocumentReader : IDocumentReader
{
    // Fields
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().UseYamlFrontMatter().Build();

    // Properties
    public IReadOnlyCollection<string> Extensions { get; } = [".md", ".markdown"];

    // Methods
    public SourceDocument Read(Stream stream, string fileName, string sha256)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return new SourceDocument
        {
            FileName = fileName,
            Sha256 = sha256,
            HasLayout = false,
            Lines = Parse(reader.ReadToEnd()),
        };
    }

    internal static List<SourceLine> Parse(string markdown)
    {
        var lines = new List<SourceLine>();
        AddBlocks(Markdown.Parse(markdown, Pipeline), string.Empty, lines);
        return lines;
    }

    // Blocks
    private static void AddBlocks(ContainerBlock container, string prefix, List<SourceLine> lines)
    {
        foreach (var block in container)
        {
            switch (block)
            {
                case ListBlock list:
                    AddList(list, lines);
                    break;
                case Table table:
                    foreach (var cell in table.OfType<TableRow>().SelectMany(row => row.OfType<TableCell>()))
                    {
                        AddBlocks(cell, string.Empty, lines);
                    }

                    break;
                case ContainerBlock nested:
                    AddBlocks(nested, prefix, lines);
                    break;
                case YamlFrontMatterBlock or HtmlBlock:
                    break;
                case CodeBlock code:
                    foreach (var line in code.Lines.Lines.Take(code.Lines.Count))
                    {
                        AddLine(line.ToString(), lines);
                    }

                    break;
                case LeafBlock { Inline: { } inline }:
                    AddLine(prefix + InlineText(inline), lines);
                    break;
            }

            prefix = string.Empty;
        }
    }

    private static void AddList(ListBlock list, List<SourceLine> lines)
    {
        foreach (var item in list.OfType<ListItemBlock>())
        {
            var marker = list.IsOrdered
                ? item.Order.ToString(CultureInfo.InvariantCulture) + list.OrderedDelimiter + " "
                : "• ";
            AddBlocks(item, marker, lines);
        }
    }

    private static void AddLine(string text, List<SourceLine> lines)
    {
        var trimmed = text.Trim();
        if (trimmed.Length > 0)
        {
            lines.Add(new SourceLine(trimmed, 1) { StartsParagraph = true });
        }
    }

    // Inlines
    private static string InlineText(ContainerInline container)
    {
        var builder = new StringBuilder();
        AppendInlines(container, builder);
        return builder.ToString();
    }

    // Walks the inline tree with an explicit stack: deeply nested emphasis (for example thousands of `*`)
    // would otherwise overflow the call stack, which .NET cannot catch.
    private static void AppendInlines(ContainerInline container, StringBuilder builder)
    {
        var resumeAfterContainer = new Stack<Inline>();
        var next = container.FirstChild;
        while (next is not null || resumeAfterContainer.TryPop(out next))
        {
            var inline = next;
            next = inline.NextSibling;
            switch (inline)
            {
                case LiteralInline literal:
                    builder.Append(literal.Content.ToString());
                    break;
                case CodeInline code:
                    builder.Append(code.Content);
                    break;
                case HtmlEntityInline entity:
                    builder.Append(entity.Transcoded.ToString());
                    break;
                case AutolinkInline link:
                    builder.Append(link.Url);
                    break;
                case LineBreakInline:
                    builder.Append(' ');
                    break;
                case ContainerInline nested:
                    if (next is not null)
                    {
                        resumeAfterContainer.Push(next);
                    }

                    next = nested.FirstChild;
                    break;
            }
        }
    }
}
