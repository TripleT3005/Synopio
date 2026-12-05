using Synopio.Engine.Localization;

namespace Synopio.Engine.Tests;

public class LanguageFileTests
{
    // Helpers
    private static LanguageCatalog CreateCatalog(params (string Code, string Content)[] files)
    {
        var directory = Directory.CreateTempSubdirectory("synopio-lang-");
        foreach (var (code, content) in files)
        {
            File.WriteAllText(Path.Combine(directory.FullName, code + LanguageFile.FileExtension), content);
        }

        var catalog = LanguageCatalog.Load("language.name = English\ngreeting = Hello\nfarewell = Bye\n", [directory.FullName]);
        directory.Delete(recursive: true);
        return catalog;
    }

    // Tests
    [Fact]
    public void ParserReadsHeaderKeysValuesAndEscapes()
    {
        var file = LanguageFile.Parse("de-x-test", "# Synopio language file: Test German (de-x-test)\n# Category: fun\n# Reviewed by: @Someone, @Other\nlanguage.name = Test\nkey.one = Line one\\nLine two\n broken line\nkey.two = a = b\n");

        Assert.Equal("Test", file.Name);
        Assert.Equal("Test German", file.EnglishName);
        Assert.Equal("fun", file.Category);
        Assert.Equal(["Someone", "Other"], file.Reviewers);
        Assert.Equal("Line one\nLine two", file.Entries["key.one"]);
        Assert.Equal("a = b", file.Entries["key.two"]);
        Assert.Equal(3, file.Entries.Count);
    }

    [Fact]
    public void CatalogFollowsWindowsLanguageAndFallsBackToBaseLanguage()
    {
        var catalog = CreateCatalog(("de", "# Category: standard\nlanguage.name = Deutsch\ngreeting = Hallo\n"));

        Assert.Equal("de", catalog.Resolve(null, ["de-AT", "de"]).Code);
        Assert.Equal("en", catalog.Resolve(null, ["fr-FR", "fr"]).Code);
        Assert.Equal("de", catalog.Resolve("de", ["en-US"]).Code);
    }

    [Fact]
    public void CatalogNeverChoosesDialectsAutomatically()
    {
        var catalog = CreateCatalog(("bar", "# Category: dialect\nlanguage.name = Boarisch\nlanguage.fallback = de\n"));

        Assert.Equal("en", catalog.Resolve(null, ["bar"]).Code);
        Assert.Equal("bar", catalog.Resolve("bar", ["en-US"]).Code);
    }

    [Fact]
    public void MissingTextsFallBackThroughDeclaredLanguage()
    {
        var catalog = CreateCatalog(
            ("de", "# Category: standard\nlanguage.name = Deutsch\ngreeting = Hallo\n"),
            ("bar", "# Category: dialect\nlanguage.name = Boarisch\nlanguage.fallback = de\nfarewell = Servus\n"));

        var chain = catalog.Chain(catalog.Find("bar")!);

        Assert.Equal(["bar", "de", "en"], chain.Select(language => language.Code));
    }
}
