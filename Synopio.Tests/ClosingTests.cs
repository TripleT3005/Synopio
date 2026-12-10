using System.IO;
using Synopio.Engine.Projects;
using Synopio.Services;
using Synopio.ViewModels;

namespace Synopio.Tests;

public class ClosingTests
{
    // Constants
    private const string CorrectedText = "Corrected by hand.";

    // Helpers
    private static async Task<MainViewModel> CreateLoadedViewModelAsync(TestFiles files, FakeDialogService dialogs)
    {
        var viewModel = files.CreateMainViewModel(dialogs);
        await viewModel.LoadDocumentAsync(viewModel.Left, files.Write("left.txt", "Left text."));
        await viewModel.LoadDocumentAsync(viewModel.Right, files.Write("right.txt", "Right text."));
        return viewModel;
    }

    // Tests
    [Fact]
    public void ClosingWithoutEditsDoesNotAsk() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);

        Assert.True(viewModel.ConfirmClose());
        Assert.Empty(dialogs.SaveQuestions);
    });

    [Fact]
    public void CancellingKeepsTheEditsAndTheWindow() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService { AskToSaveResult = SaveChoice.Cancel };
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = CorrectedText;

        Assert.False(viewModel.ConfirmClose());
        Assert.Single(dialogs.SaveQuestions);
        Assert.Equal(CorrectedText, viewModel.Right.Text);
    });

    [Fact]
    public void DiscardingClosesWithoutSaving() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService { AskToSaveResult = SaveChoice.Discard, SaveFileResult = Path.Combine(files.DirectoryPath, "unused" + SynopioProject.FileExtension) };
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Left.Text = CorrectedText;

        Assert.True(viewModel.ConfirmClose());
        Assert.False(File.Exists(dialogs.SaveFileResult));
    });

    [Fact]
    public void SavingWritesTheEditsToAProjectAndCloses() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var project = Path.Combine(files.DirectoryPath, "saved" + SynopioProject.FileExtension);
        var dialogs = new FakeDialogService { AskToSaveResult = SaveChoice.Save, SaveFileResult = project };
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = CorrectedText;

        Assert.True(viewModel.ConfirmClose());
        Assert.Equal(CorrectedText, ProjectSerializer.Load(project).Right?.EditedText);
    });

    [Fact]
    public void CancellingTheSaveDialogKeepsTheWindow() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService { AskToSaveResult = SaveChoice.Save, SaveFileResult = null };
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = CorrectedText;

        Assert.False(viewModel.ConfirmClose());
    });

    [Fact]
    public void EditsSavedInAProjectDoNotAskUntilTheNextEdit() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var project = Path.Combine(files.DirectoryPath, "saved" + SynopioProject.FileExtension);
        var dialogs = new FakeDialogService { SaveFileResult = project };
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = CorrectedText;

        viewModel.SaveProjectCommand.Execute(null);
        Assert.True(viewModel.ConfirmClose());

        viewModel.Right.Text = CorrectedText + " Again.";
        Assert.False(viewModel.ConfirmClose());
        Assert.Single(dialogs.SaveQuestions);
    });

    [Fact]
    public void EditsLoadedFromAProjectDoNotAsk() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var project = Path.Combine(files.DirectoryPath, "saved" + SynopioProject.FileExtension);
        var dialogs = new FakeDialogService { SaveFileResult = project };
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = CorrectedText;
        viewModel.SaveProjectCommand.Execute(null);

        var reopened = files.CreateMainViewModel(dialogs);
        await reopened.LoadProjectAsync(project);

        Assert.True(reopened.Right.IsEdited);
        Assert.True(reopened.ConfirmClose());
        Assert.Empty(dialogs.SaveQuestions);
    });

    [Fact]
    public void ReExtractedTextDoesNotAsk() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = await CreateLoadedViewModelAsync(files, dialogs);
        viewModel.Right.Text = CorrectedText;

        viewModel.RegenerateRightCommand.Execute(null);
        await TestFiles.WaitUntilAsync(() => !viewModel.Right.IsEdited && !viewModel.Right.IsBusy);

        Assert.Single(dialogs.Confirmations);
        Assert.True(viewModel.ConfirmClose());
        Assert.Empty(dialogs.SaveQuestions);
    });
}
