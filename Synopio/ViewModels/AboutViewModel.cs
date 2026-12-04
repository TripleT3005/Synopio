using System.Diagnostics;
using System.Reflection;
using Synopio.Core;

namespace Synopio.ViewModels;

public sealed class AboutViewModel
{
    // Constructor
    public AboutViewModel()
    {
        OpenLinkCommand = new RelayCommand(parameter =>
        {
            if (parameter is string url && url.StartsWith("https://", StringComparison.Ordinal))
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        });
    }

    // Properties
    public static string Version
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
            var separator = version.IndexOf('+', StringComparison.Ordinal);
            return separator < 0 ? version : version[..separator];
        }
    }

    public static string Copyright => Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;

    public static string WebsiteUrl { get; } = Metadata("ProjectUrl");

    public static string WebsiteDisplay { get; } = WebsiteUrl.Replace("https://", string.Empty, StringComparison.Ordinal).TrimEnd('/');

    public static string IssuesUrl { get; } = Metadata("RepositoryUrl") + "/issues";

    public RelayCommand OpenLinkCommand { get; }

    // Methods
    private static string Metadata(string key) =>
        Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Single(attribute => attribute.Key == key).Value
        ?? throw new InvalidOperationException(key);
}
