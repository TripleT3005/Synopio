using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Synopio.Engine.Comparison;

namespace Synopio.Engine.Tests;

public partial class VersionTests
{
    // Helpers
    private const string Unreleased = "Unreleased";

    private static string ProjectVersion => BuildProperty("Version");

    private static string DotNetVersion => BuildProperty("DotNetVersion");

    private static string BuildProperty(string name) =>
        XDocument.Load(Path.Combine(TestPaths.RepositoryRoot, "Directory.Build.props")).Descendants(name).Single().Value.Trim();

    private static string? ChangelogProblem(string changelog, string version)
    {
        var headings = ChangelogSectionPattern().Matches(changelog.ReplaceLineEndings("\n"));
        var unreleasedIndex = headings.Select(heading => heading.Groups["version"].Value).ToList().IndexOf(Unreleased);
        if (unreleasedIndex > 0)
        {
            return $"[{Unreleased}] must be the first section";
        }

        if (unreleasedIndex == 0 && !IsEmptyOrBilingual(headings[0].Groups["body"].Value))
        {
            return $"the [{Unreleased}] entries need English and Deutsch";
        }

        var newest = headings.FirstOrDefault(heading => heading.Groups["version"].Value != Unreleased);
        if (newest is null || newest.Groups["version"].Value != version)
        {
            return $"the newest version section must be [{version}]";
        }

        return ReleaseDatePattern().IsMatch(newest.Groups["suffix"].Value)
            ? null
            : $"the heading of [{version}] needs the form '## [{version}] - YYYY-MM-DD'";
    }

    private static bool IsEmptyOrBilingual(string section)
    {
        if (string.IsNullOrWhiteSpace(section))
        {
            return true;
        }

        var english = section.IndexOf("\n### English\n", StringComparison.Ordinal);
        var german = section.IndexOf("\n### Deutsch\n", StringComparison.Ordinal);
        return english >= 0
            && german > english
            && section[english..german].Contains("\n- ", StringComparison.Ordinal)
            && section[german..].Contains("\n- ", StringComparison.Ordinal);
    }

    // Tests
    [Fact]
    public void VersionIsSemantic()
    {
        Assert.Matches(SemanticVersionPattern(), ProjectVersion);
    }

    [Fact]
    public void AssembliesUseProjectVersion()
    {
        var informational = typeof(SynopsisBuilder).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;

        Assert.Equal(ProjectVersion, informational.Split('+')[0]);
    }

    [Fact]
    public void SdkInGlobalJsonMatchesDotNetVersion()
    {
        using var globalJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, "global.json")));
        var sdk = globalJson.RootElement.GetProperty("sdk").GetProperty("version").GetString() ?? string.Empty;

        Assert.StartsWith(DotNetVersion + ".", sdk, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadmeNamesDotNetVersion()
    {
        var readme = File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, "README.md"));
        var major = DotNetVersion.Split('.')[0];

        Assert.All(DotNetMentionPattern().Matches(readme), match => Assert.Equal(major, match.Groups["major"].Value));
        Assert.All(RuntimeLinkPattern().Matches(readme), match => Assert.Equal(DotNetVersion, match.Groups["version"].Value));
        Assert.NotEmpty(RuntimeLinkPattern().Matches(readme));
    }

    [Fact]
    public void NewestChangelogSectionMatchesProjectVersion()
    {
        var changelog = File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, "CHANGELOG.md"));

        Assert.Null(ChangelogProblem(changelog, ProjectVersion));
    }

    [Theory]
    [InlineData("# Changelog\n\n## [0.2.0] - 2026-12-01\n\n### English\n\n- New\n\n## [0.1.0] - 2026-11-30\n", null)]
    [InlineData("# Changelog\n\n## [Unreleased]\n\n## [0.2.0] - 2026-12-01\n", null)]
    [InlineData("# Changelog\n\n## [Unreleased]\n\n### English\n\n- New\n\n### Deutsch\n\n- Neu\n\n## [0.2.0] - 2026-12-01\n", null)]
    [InlineData("# Changelog\r\n\r\n## [Unreleased]\r\n\r\n### English\r\n\r\n- New\r\n\r\n### Deutsch\r\n\r\n- Neu\r\n\r\n## [0.2.0] - 2026-12-01\r\n", null)]
    [InlineData("# Changelog\n\n## [0.2.0] - 2026-12-01\n\n## [Unreleased]\n", "must be the first section")]
    [InlineData("# Changelog\n\n## [Unreleased]\n\n### English\n\n- New\n\n## [0.2.0] - 2026-12-01\n", "need English and Deutsch")]
    [InlineData("# Changelog\n\n## [Unreleased]\n\n### Deutsch\n\n- Neu\n\n### English\n\n- New\n\n## [0.2.0] - 2026-12-01\n", "need English and Deutsch")]
    [InlineData("# Changelog\n\n## [0.1.0] - 2026-11-30\n", "newest version section must be [0.2.0]")]
    [InlineData("# Changelog\n\n## [0.1.0] - 2026-11-30\n\n## [0.2.0] - 2026-12-01\n", "newest version section must be [0.2.0]")]
    [InlineData("# Changelog\n", "newest version section must be [0.2.0]")]
    [InlineData("# Changelog\n\n## [0.2.0]\n", "needs the form")]
    [InlineData("# Changelog\n\n## [0.2.0] – 2026-12-01\n", "needs the form")]
    public void ChangelogIsChecked(string changelog, string? expectedProblem)
    {
        var problem = ChangelogProblem(changelog, "0.2.0");

        if (expectedProblem is null)
        {
            Assert.Null(problem);
        }
        else
        {
            Assert.Contains(expectedProblem, problem, StringComparison.Ordinal);
        }
    }

    [GeneratedRegex(@"^## \[(?<version>[^\]\n]+)\](?<suffix>[^\n]*)\n?(?<body>(?:(?!## \[).*\n?)*)", RegexOptions.Multiline)]
    private static partial Regex ChangelogSectionPattern();

    [GeneratedRegex(@"^ - \d{4}-\d{2}-\d{2}$")]
    private static partial Regex ReleaseDatePattern();

    [GeneratedRegex(@"\.NET (?<major>\d+)\b")]
    private static partial Regex DotNetMentionPattern();

    [GeneratedRegex(@"dotnet\.microsoft\.com/download/dotnet/(?<version>[\d.]+)\)")]
    private static partial Regex RuntimeLinkPattern();

    [GeneratedRegex(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$")]
    private static partial Regex SemanticVersionPattern();
}
