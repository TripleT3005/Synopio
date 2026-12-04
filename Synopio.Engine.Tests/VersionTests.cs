using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Synopio.Engine.Comparison;

namespace Synopio.Engine.Tests;

public partial class VersionTests
{
    // Helpers
    private static string ProjectVersion => BuildProperty("Version");

    private static string DotNetVersion => BuildProperty("DotNetVersion");

    private static string BuildProperty(string name) =>
        XDocument.Load(Path.Combine(TestPaths.RepositoryRoot, "Directory.Build.props")).Descendants(name).Single().Value.Trim();

    private static string Changelog => File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, "CHANGELOG.md")).Replace("\r\n", "\n", StringComparison.Ordinal);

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
    public void ChangelogStartsWithSectionOfCurrentVersion()
    {
        var sections = ReleaseHeadingPattern().Matches(Changelog).Select(match => match.Groups["version"].Value).ToList();

        Assert.NotEmpty(sections);
        Assert.Equal(ProjectVersion, sections[0]);
        Assert.Equal(sections.Count, sections.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void ChangelogSectionOfCurrentVersionIsBilingual()
    {
        var heading = ReleaseHeadingPattern().Matches(Changelog).First(match => match.Groups["version"].Value == ProjectVersion);
        var next = Changelog.IndexOf("\n## [", heading.Index + heading.Length, StringComparison.Ordinal);
        var section = next < 0 ? Changelog[heading.Index..] : Changelog[heading.Index..next];

        Assert.Contains("\n### English\n", section, StringComparison.Ordinal);
        Assert.Contains("\n### Deutsch\n", section, StringComparison.Ordinal);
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

    [GeneratedRegex(@"\.NET (?<major>\d+)\b")]
    private static partial Regex DotNetMentionPattern();

    [GeneratedRegex(@"dotnet\.microsoft\.com/download/dotnet/(?<version>[\d.]+)\)")]
    private static partial Regex RuntimeLinkPattern();

    [GeneratedRegex(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$")]
    private static partial Regex SemanticVersionPattern();

    [GeneratedRegex(@"^## \[(?<version>\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?)\] – \d{4}-\d{2}-\d{2}$", RegexOptions.Multiline)]
    private static partial Regex ReleaseHeadingPattern();
}
