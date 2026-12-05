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

    [GeneratedRegex(@"\.NET (?<major>\d+)\b")]
    private static partial Regex DotNetMentionPattern();

    [GeneratedRegex(@"dotnet\.microsoft\.com/download/dotnet/(?<version>[\d.]+)\)")]
    private static partial Regex RuntimeLinkPattern();

    [GeneratedRegex(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$")]
    private static partial Regex SemanticVersionPattern();
}
