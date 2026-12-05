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
