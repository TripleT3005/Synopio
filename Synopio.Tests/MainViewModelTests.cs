using System.IO;
using Synopio.Services;
using Synopio.ViewModels;

namespace Synopio.Tests;

public class MainViewModelTests
{
    // Helpers
    private static MainViewModel CreateViewModel(TestFiles files, FakeDialogService dialogs) =>
        new(dialogs, new SettingsService(Path.Combine(files.DirectoryPath, "settings.json")));

    // Tests
    [Fact]
    public void DropWhileSlotLoadsIsIgnored() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var dialogs = new FakeDialogService();
        var viewModel = CreateViewModel(files, dialogs);
        var first = files.Write("first.txt", TestFiles.LongText("First"));
        var second = files.Write("second.txt", "Second.");

        var firstLoad = viewModel.LoadDocumentAsync(viewModel.Left, first);
        var secondLoad = viewModel.LoadDocumentAsync(viewModel.Left, second);

        Assert.True(secondLoad.IsCompleted);
        await firstLoad;
        Assert.Equal(first, viewModel.Left.FilePath);
        Assert.False(viewModel.Left.IsBusy);
        Assert.Empty(dialogs.Errors);
    });

    [Fact]
    public void ProjectCannotBeOpenedWhileDocumentLoads() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var viewModel = CreateViewModel(files, new FakeDialogService());

        var load = viewModel.LoadDocumentAsync(viewModel.Right, files.Write("right.txt", TestFiles.LongText("Right")));

        Assert.False(viewModel.OpenProjectCommand.CanExecute(null));
        await load;
        Assert.True(viewModel.OpenProjectCommand.CanExecute(null));
    });
}
