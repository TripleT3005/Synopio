using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Synopio.Engine.Projects;
using Synopio.Localization;
using Synopio.Services;
using Synopio.ViewModels;
using Synopio.Views;

namespace Synopio;

public partial class App : Application
{
    // Fields
    private readonly DialogService _dialogs = new();
    private bool _isReportingError;

    // Startup
    protected override async void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        base.OnStartup(e);

        var viewModel = new MainViewModel(_dialogs, new SettingsService());
        var window = new MainWindow(viewModel, new WindowPlacementService(), _dialogs);
        MainWindow = window;
        window.Show();

        var files = e.Args.Where(File.Exists).ToList();
        var project = files.FirstOrDefault(file => string.Equals(Path.GetExtension(file), SynopioProject.FileExtension, StringComparison.OrdinalIgnoreCase));
        if (project != null)
        {
            await viewModel.LoadProjectAsync(project);
            return;
        }

        if (files.Count > 0)
        {
            await viewModel.LoadDocumentAsync(viewModel.Left, files[0]);
        }

        if (files.Count > 1)
        {
            await viewModel.LoadDocumentAsync(viewModel.Right, files[1]);
        }
    }

    // Error handling
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // A second error while the message is still open points to a broken state, so the app ends then.
        if (_isReportingError)
        {
            return;
        }

        _isReportingError = true;
        try
        {
            _dialogs.ShowError(Localizer.Instance.Format("error.unexpected", e.Exception.Message));
        }
        finally
        {
            _isReportingError = false;
        }

        e.Handled = true;
        if (MainWindow is not { IsLoaded: true })
        {
            Shutdown(1);
        }
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Trace.TraceError(e.Exception.ToString());
        e.SetObserved();
    }
}
