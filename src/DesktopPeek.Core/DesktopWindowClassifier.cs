namespace DesktopPeek.Core;

/// <summary>
/// Classifies Win32 window class names to determine whether a point belongs to the desktop surface.
/// </summary>
public static class DesktopWindowClassifier
{
    private static readonly HashSet<string> DesktopClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "SHELLDLL_DefView",
        "SysListView32"
    };

    public static bool IsDesktopWindowClass(string? className)
    {
        if (string.IsNullOrWhiteSpace(className))
            return false;

        return DesktopClasses.Contains(className);
    }
}
