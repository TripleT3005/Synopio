using Synopio.Engine.Projects;

namespace Synopio.Engine.Tests;

public class ProjectPathPolicyTests
{
    // Constants
    private const string LocalProject = @"C:\Projects\comparison.synopio";
    private const string SharedProject = @"\\nas.example.test\team\projects\comparison.synopio";

    // Tests
    [Theory]
    [InlineData(@"C:\Documents\old.pdf")]
    [InlineData(@"D:\old.pdf")]
    [InlineData(@"documents\old.pdf")]
    public void LocalPathsMayBeOpened(string documentPath)
    {
        Assert.True(ProjectPathPolicy.MayOpen(documentPath, LocalProject));
        Assert.True(ProjectPathPolicy.MayOpen(documentPath, SharedProject));
    }

    [Theory]
    [InlineData(@"\\files.example.test\share\old.pdf")]
    [InlineData("//files.example.test/share/old.pdf")]
    [InlineData(@"\/files.example.test/share\old.pdf")]
    [InlineData(@" \\files.example.test\share\old.pdf")]
    [InlineData(@"\\files.example.test@SSL\DavWWWRoot\old.pdf")]
    [InlineData(@"\\nas.example.test\team\old.pdf")]
    public void NetworkPathsAreRefusedForLocalProjects(string documentPath)
    {
        Assert.False(ProjectPathPolicy.MayOpen(documentPath, LocalProject));
    }

    [Theory]
    [InlineData(@"\\?\C:\Documents\old.pdf")]
    [InlineData(@"\\?\UNC\nas.example.test\team\old.pdf")]
    [InlineData(@"\\.\pipe\old")]
    [InlineData(@"\\.\C:\Documents\old.pdf")]
    [InlineData(@"\??\UNC\nas.example.test\team\old.pdf")]
    [InlineData("//?/C:/Documents/old.pdf")]
    public void DevicePathsAreAlwaysRefused(string documentPath)
    {
        Assert.False(ProjectPathPolicy.MayOpen(documentPath, LocalProject));
        Assert.False(ProjectPathPolicy.MayOpen(documentPath, SharedProject));
    }

    [Theory]
    [InlineData(@"\\nas.example.test\team\documents\old.pdf")]
    [InlineData(@"\\NAS.example.test\Team\old.pdf")]
    [InlineData("//nas.example.test/team/old.pdf")]
    public void PathsOnTheShareOfTheProjectMayBeOpened(string documentPath)
    {
        Assert.True(ProjectPathPolicy.MayOpen(documentPath, SharedProject));
    }

    [Theory]
    [InlineData(@"\\nas.example.test\other\old.pdf")]
    [InlineData(@"\\files.example.test\team\old.pdf")]
    [InlineData(@"\\\nas.example.test\team\old.pdf")]
    [InlineData(@"\\nas.example.test\old.pdf")]
    public void PathsOnOtherSharesAreRefusedForSharedProjects(string documentPath)
    {
        Assert.False(ProjectPathPolicy.MayOpen(documentPath, SharedProject));
    }
}
