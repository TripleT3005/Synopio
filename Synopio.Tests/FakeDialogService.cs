using Synopio.Services;

namespace Synopio.Tests;

internal sealed class FakeDialogService : IDialogService
{
    // Properties
    public bool ConfirmResult { get; set; } = true;

    public List<string> Confirmations { get; } = [];

    public List<string> Errors { get; } = [];

    // Methods
    public string? OpenFile(string filter) => null;

    public string? SaveFile(string filter, string defaultFileName) => null;

    public bool Confirm(string message)
    {
        Confirmations.Add(message);
        return ConfirmResult;
    }

    public void ShowError(string message) => Errors.Add(message);

    public void ShowAbout()
    {
    }
}
