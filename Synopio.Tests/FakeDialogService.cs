using Synopio.Services;

namespace Synopio.Tests;

internal sealed class FakeDialogService : IDialogService
{
    // Properties
    public bool ConfirmResult { get; set; } = true;

    public List<string> Confirmations { get; } = [];

    public List<string> Errors { get; } = [];

    public SaveChoice AskToSaveResult { get; set; } = SaveChoice.Cancel;

    public List<string> SaveQuestions { get; } = [];

    public string? SaveFileResult { get; set; }

    // Methods
    public string? OpenFile(string filter) => null;

    public string? SaveFile(string filter, string defaultFileName) => SaveFileResult;

    public bool Confirm(string message)
    {
        Confirmations.Add(message);
        return ConfirmResult;
    }

    public SaveChoice AskToSave(string message)
    {
        SaveQuestions.Add(message);
        return AskToSaveResult;
    }

    public void ShowError(string message) => Errors.Add(message);

    public void ShowAbout()
    {
    }
}
