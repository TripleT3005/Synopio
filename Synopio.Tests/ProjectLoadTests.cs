using System.IO;
using Synopio.Engine.Comparison;
using Synopio.Engine.Documents;
using Synopio.Engine.Projects;
using Synopio.Localization;
using Synopio.ViewModels;

namespace Synopio.Tests;

public class ProjectLoadTests
{
    // Helpers
    private static async Task<MainViewModel> CreateLoadedViewModelAsync(TestFiles files, FakeDialogService dialogs)
    {
        var viewModel = files.CreateMainViewModel(dialogs);
        await viewModel.LoadDocumentAsync(viewModel.Left, files.Write("previous-left.txt", "Previous left."));
        await viewModel.LoadDocumentAsync(viewModel.Right, files.Write("previous-right.txt", "Previous right."));
        return viewModel;
    }

    private static ProjectDocument Document(string path, string? sha256 = null) => new()
    {
        Path = path,
        Sha256 = sha256 ?? DocumentLoader.Load(path).Sha256,
    };

    private static string WriteProject(TestFiles files, ProjectDocument? left, ProjectDocument? right)
    {
        var path = Path.Combine(files.DirectoryPath, "test" + SynopioProject.FileExtension);
        ProjectSerializer.Save(path, new SynopioProject
        {
            Left = left,
            Right = right,
            Comparison = new ComparisonOptions { IgnoreCase = true },
        });
        return path;
    }

    // Tests
    [Fact]
    public void ProjectWithReadableDocumentsReplacesBothSides() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), Document(files.Write("right.txt", "Project right.")));

        await viewModel.LoadProjectAsync(project);

        Assert.Contains("Project left", viewModel.Left.Text, StringComparison.Ordinal);
        Assert.Contains("Project right", viewModel.Right.Text, StringComparison.Ordinal);
        Assert.True(viewModel.IgnoreCase);
        Assert.Empty(dialogs.Errors);
        Assert.Empty(dialogs.Confirmations);
    });

    [Fact]
    public void UnreadableDocumentLeavesPreviousStateUnchanged() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        var broken = files.Write("broken.pdf", "This is not a PDF file.");
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), new ProjectDocument { Path = broken, Sha256 = "0" });

        await viewModel.LoadProjectAsync(project);

        Assert.EndsWith("previous-left.txt", viewModel.Left.FilePath, StringComparison.Ordinal);
        Assert.Contains("Previous left", viewModel.Left.Text, StringComparison.Ordinal);
        Assert.EndsWith("previous-right.txt", viewModel.Right.FilePath, StringComparison.Ordinal);
        Assert.False(viewModel.IgnoreCase);
        Assert.Single(dialogs.Errors);
        Assert.False(viewModel.Left.IsBusy);
        Assert.False(viewModel.Right.IsBusy);
    });

    [Fact]
    public void MissingDocumentClearsItsSide() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        await TestFiles.WaitUntilAsync(() => viewModel.Rows.Count > 0);
        var missing = Path.Combine(files.DirectoryPath, "missing.txt");
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), new ProjectDocument { Path = missing, Sha256 = "0" });

        await viewModel.LoadProjectAsync(project);

        Assert.Contains("Project left", viewModel.Left.Text, StringComparison.Ordinal);
        Assert.False(viewModel.Right.HasDocument);
        Assert.Equal(string.Empty, viewModel.Right.Text);
        Assert.Empty(viewModel.Rows);
        Assert.Single(dialogs.Errors);
    });

    [Theory]
    [InlineData(@"\\files.example.test\share\right.txt")]
    [InlineData("//files.example.test/share/right.txt")]
    [InlineData(@"\\?\UNC\files.example.test\share\right.txt")]
    [InlineData(@"\\.\pipe\right")]
    public void NetworkOrDevicePathIsRefusedAndClearsItsSide(string documentPath) => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), new ProjectDocument { Path = documentPath, Sha256 = "0" });

        await viewModel.LoadProjectAsync(project);

        var refusedPath = ProjectSerializer.Load(project).Right!.Path;
        Assert.Equal(Localizer.Instance.Format("error.projectPathRefused", refusedPath), Assert.Single(dialogs.Errors));
        Assert.Contains("Project left", viewModel.Left.Text, StringComparison.Ordinal);
        Assert.False(viewModel.Right.HasDocument);
        Assert.Empty(dialogs.Confirmations);
    });

    [Fact]
    public void CompareStillRunningDoesNotRestoreClearedSynopsis() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = files.CreateMainViewModel(dialogs);
        await viewModel.LoadDocumentAsync(viewModel.Left, files.Write("previous-left.txt", TestFiles.LongText("Left")));
        await viewModel.LoadDocumentAsync(viewModel.Right, files.Write("previous-right.txt", TestFiles.LongText("Right")));
        await TestFiles.WaitUntilAsync(() => viewModel.IsComparing);
        var missing = Path.Combine(files.DirectoryPath, "missing.txt");
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), new ProjectDocument { Path = missing, Sha256 = "0" });

        await viewModel.LoadProjectAsync(project);
        Assert.True(viewModel.IsComparing);
        await TestFiles.WaitUntilAsync(() => !viewModel.IsComparing);

        Assert.False(viewModel.Right.HasDocument);
        Assert.Empty(viewModel.Rows);
        Assert.False(viewModel.ExportDocxCommand.CanExecute(null));
    });

    [Fact]
    public void ChangedDocumentThatIsDeclinedClearsItsSide() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), Document(files.Write("right.txt", "Project right."), sha256: "0"));
        dialogs.ConfirmResult = false;

        await viewModel.LoadProjectAsync(project);

        Assert.Contains("Project left", viewModel.Left.Text, StringComparison.Ordinal);
        Assert.False(viewModel.Right.HasDocument);
        Assert.Single(dialogs.Confirmations);
    });

    [Fact]
    public void EditedTextIsKeptWhenDiscardingIsDeclined() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = "Corrected by hand.";
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), Document(files.Write("right.txt", "Project right.")));
        dialogs.ConfirmResult = false;

        await viewModel.LoadProjectAsync(project);

        Assert.Single(dialogs.Confirmations);
        Assert.Equal("Corrected by hand.", viewModel.Right.Text);
        Assert.True(viewModel.Right.IsEdited);
        Assert.EndsWith("previous-left.txt", viewModel.Left.FilePath, StringComparison.Ordinal);
    });

    [Fact]
    public void EditedTextIsReplacedWhenDiscardingIsConfirmed() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = "Corrected by hand.";
        var project = WriteProject(files, Document(files.Write("left.txt", "Project left.")), Document(files.Write("right.txt", "Project right.")));

        await viewModel.LoadProjectAsync(project);

        Assert.Single(dialogs.Confirmations);
        Assert.Contains("Project right", viewModel.Right.Text, StringComparison.Ordinal);
        Assert.False(viewModel.Right.IsEdited);
    });

    [Theory]
    [InlineData("""{"formatVersion": 1, "left": {"path": null, "sha256": "abc"}}""")]
    [InlineData("""{"formatVersion": 1, "comparison": null}""")]
    public void ProjectWithNullFieldShowsLoadErrorAndKeepsState(string json) => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        var project = files.Write("broken" + SynopioProject.FileExtension, json);

        await viewModel.LoadProjectAsync(project);

        var error = Assert.Single(dialogs.Errors);
        Assert.Contains("broken" + SynopioProject.FileExtension, error, StringComparison.Ordinal);
        Assert.EndsWith("previous-left.txt", viewModel.Left.FilePath, StringComparison.Ordinal);
        Assert.EndsWith("previous-right.txt", viewModel.Right.FilePath, StringComparison.Ordinal);
        Assert.False(viewModel.Left.IsBusy);
        Assert.False(viewModel.Right.IsBusy);
    });
}
