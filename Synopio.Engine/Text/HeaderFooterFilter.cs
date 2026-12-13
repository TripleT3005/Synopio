using System.Text.RegularExpressions;
using Synopio.Engine.Documents;

namespace Synopio.Engine.Text;

internal static partial class HeaderFooterFilter
{
    // Constants
    private const int ZoneLineCount = 3;
    private const double ZoneShare = 0.1;
    private const int MinimumRepetitions = 3;
    private const double MinimumPageShare = 0.05;
    private const double PositionTolerance = 0.5;

    // Methods
    public static List<SourceLine> Apply(IReadOnlyList<SourceLine> lines)
    {
        var pages = lines.GroupBy(line => line.PageNumber).ToList();
        if (pages.Count < 2)
        {
            return [.. lines];
        }

        var hasLayout = lines.Any(line => line.Bottom > 0);
        var top = hasLayout ? lines.Min(line => line.Top) : 0;
        var bottom = hasLayout ? lines.Max(line => line.Bottom) : 0;
        var margin = (bottom - top) * ZoneShare;

        var zoneLines = pages.SelectMany(page =>
        {
            var pageLines = page.ToList();
            return hasLayout
                ? pageLines.Where(line => line.Top <= top + margin || line.Bottom >= bottom - margin)
                : pageLines.Take(ZoneLineCount).Concat(pageLines.Skip(Math.Max(ZoneLineCount, pageLines.Count - ZoneLineCount)));
        }).ToList();

        var threshold = pages.Count < MinimumRepetitions ? pages.Count : Math.Max(MinimumRepetitions, (int)Math.Ceiling(pages.Count * MinimumPageShare));
        var runningLines = new HashSet<SourceLine>(zoneLines.Where(line => PageNumberPattern().IsMatch(line.Text)), ReferenceEqualityComparer.Instance);
        foreach (var cluster in zoneLines.GroupBy(line => CreateKey(line.Text), StringComparer.Ordinal).SelectMany(ClusterByPosition))
        {
            if (cluster.Select(line => line.PageNumber).Distinct().Count() >= threshold)
            {
                runningLines.UnionWith(cluster);
            }
        }

        return [.. lines.Where(line => !runningLines.Contains(line))];
    }

    // Running headers and footers sit at the same height on every page, so only lines at about the same height are counted together.
    private static IEnumerable<List<SourceLine>> ClusterByPosition(IEnumerable<SourceLine> lines)
    {
        var cluster = new List<SourceLine>();
        foreach (var line in lines.OrderBy(line => line.Top))
        {
            if (cluster.Count > 0 && line.Top - cluster[^1].Top > Math.Max(cluster[^1].FontSize, line.FontSize) * PositionTolerance)
            {
                yield return cluster;
                cluster = [];
            }

            cluster.Add(line);
        }

        if (cluster.Count > 0)
        {
            yield return cluster;
        }
    }

    // The number of a heading such as "§ 3" stays in the key, so the headings of different sections at the top of several pages are not taken for a running header.
    internal static string CreateKey(string text)
    {
        var heading = NumberedHeadingPattern().Match(text);
        var key = heading.Value + DigitPattern().Replace(text[heading.Length..], "#");
        return WhitespacePattern().Replace(key, " ").Trim().ToLowerInvariant();
    }

    [GeneratedRegex(@"^[\s\-–—|]*((seite|page|s\.)\s*\|?\s*)?\d{1,4}(\s*(von|of|/)\s*\d{1,4})?[\s\-–—|]*$", RegexOptions.IgnoreCase)]
    private static partial Regex PageNumberPattern();

    [GeneratedRegex(@"^\s*(§+|Art(ikel|\.)|Article|Anlage|Anhang|Annex|Appendix|Abschnitt|Kapitel|Chapter|Section|Teil|Part)\s*\d+", RegexOptions.IgnoreCase)]
    private static partial Regex NumberedHeadingPattern();

    [GeneratedRegex(@"\d+")]
    private static partial Regex DigitPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
