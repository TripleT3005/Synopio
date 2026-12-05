using System.IO;
using Synopio.Services;
using Synopio.ViewModels;

namespace Synopio.Tests;

internal sealed class TestFiles : IDisposable
{
    // Constructor
    public TestFiles()
    {
        Directory.CreateDirectory(DirectoryPath);
    }

    // Properties
    public string DirectoryPath { get; } = Path.Combine(Path.GetTempPath(), "Synopio.Tests", Path.GetRandomFileName());

    // Methods
    public string Write(string fileName, string content)
    {
        var path = Path.Combine(DirectoryPath, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    public MainViewModel CreateMainViewModel(FakeDialogService dialogs) =>
        new(dialogs, new SettingsService(Path.Combine(DirectoryPath, "settings.json")));

    public static string LongText(string marker) =>
        string.Join(Environment.NewLine + Environment.NewLine, Enumerable.Range(1, 5000).Select(number => $"{marker} paragraph {number}."));

    public static async Task WaitUntilAsync(Func<bool> condition)
    {
        var timeout = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow > timeout)
            {
                throw new TimeoutException();
            }

            await Task.Delay(10);
        }
    }

    public void Dispose() => Directory.Delete(DirectoryPath, recursive: true);
}
