using System.Windows.Threading;
using Synopio.ViewModels;

namespace Synopio.Tests;

public class DocumentSlotViewModelTests
{
    // Tests
    [Fact]
    public void SettingChangeDuringLoadKeepsSlotBusyUntilEverythingEnds() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var slot = new DocumentSlotViewModel("document.left");
        await slot.LoadAsync(files.Write("old.txt", "Old text."));
        var busyStates = new List<bool>();
        slot.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DocumentSlotViewModel.IsBusy))
            {
                busyStates.Add(slot.IsBusy);
            }
        };

        var load = slot.LoadAsync(files.Write("new.txt", TestFiles.LongText("New text")));
        slot.RepairLigatures = false;
        await load;
        await TestFiles.WaitUntilAsync(() => !slot.IsBusy);

        Assert.Equal([true, false], busyStates);
        Assert.EndsWith("new.txt", slot.FilePath, StringComparison.Ordinal);
        Assert.Contains("New text", slot.Text, StringComparison.Ordinal);
        Assert.False(slot.IsEdited);
    });

    [Fact]
    public void EditDuringPreparationIsKept() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var slot = new DocumentSlotViewModel("document.left");
        await slot.LoadAsync(files.Write("document.txt", TestFiles.LongText("Prepared")));

        slot.RepairLigatures = false;
        Assert.True(slot.IsBusy);
        slot.Text = "Corrected by hand.";
        await TestFiles.WaitUntilAsync(() => !slot.IsBusy);

        Assert.Equal("Corrected by hand.", slot.Text);
        Assert.True(slot.IsEdited);
    });

    [Fact]
    public void EditOfPreviousDocumentIsReplacedByNewDocument() => DispatcherRunner.Run(async () =>
    {
        using var files = new TestFiles();
        var slot = new DocumentSlotViewModel("document.left");
        await slot.LoadAsync(files.Write("old.txt", "Old text."));
        slot.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DocumentSlotViewModel.Source))
            {
                // Queued behind the synchronous part of the load, so the edit lands while the new text is prepared.
                _ = Dispatcher.CurrentDispatcher.InvokeAsync(() => slot.Text = "Old text, corrected.");
            }
        };

        await slot.LoadAsync(files.Write("new.txt", TestFiles.LongText("New text")));
        await TestFiles.WaitUntilAsync(() => !slot.IsBusy);

        Assert.Contains("New text", slot.Text, StringComparison.Ordinal);
        Assert.False(slot.IsEdited);
    });

    [Fact]
    public void BusyScopesNest()
    {
        var slot = new DocumentSlotViewModel("document.left");
        var changes = 0;
        slot.PropertyChanged += (_, e) => changes += e.PropertyName == nameof(DocumentSlotViewModel.IsBusy) ? 1 : 0;

        slot.BeginBusy();
        slot.BeginBusy();
        slot.EndBusy();
        Assert.True(slot.IsBusy);
        slot.EndBusy();

        Assert.False(slot.IsBusy);
        Assert.Equal(2, changes);
    }
}
