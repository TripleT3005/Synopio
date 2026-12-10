namespace Synopio.Engine.Projects;

// Opening a path on a network share makes Windows sign in to that server with the user's account (SMB or WebDAV),
// and a device path can reach anything. A project file may come from someone else, so such paths are only opened
// when the user chose them, or when they lie on the share the project itself was opened from.
public static class ProjectPathPolicy
{
    // Constants
    private const string UncPrefix = @"\\";

    // Fields
    private static readonly string[] DevicePrefixes = [@"\\?\", @"\\.\", @"\??\"];

    // Methods
    public static bool MayOpen(string documentPath, string projectPath)
    {
        ArgumentNullException.ThrowIfNull(documentPath);
        ArgumentNullException.ThrowIfNull(projectPath);

        var document = Normalize(documentPath);
        if (IsDevicePath(document))
        {
            return false;
        }

        if (!document.StartsWith(UncPrefix, StringComparison.Ordinal))
        {
            return true;
        }

        var project = Normalize(projectPath);
        return !IsDevicePath(project)
            && ShareOf(project) is { } projectShare
            && string.Equals(ShareOf(document), projectShare, StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string path) => path.TrimStart().Replace('/', '\\');

    private static bool IsDevicePath(string path) => DevicePrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));

    private static string? ShareOf(string path)
    {
        if (!path.StartsWith(UncPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var parts = path[UncPrefix.Length..].Split('\\');
        return parts.Length >= 2 && parts[0].Length > 0 && parts[1].Length > 0 ? $@"{parts[0]}\{parts[1]}" : null;
    }
}
