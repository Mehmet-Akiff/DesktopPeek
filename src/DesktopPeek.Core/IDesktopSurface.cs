namespace DesktopPeek.Core;

/// <summary>
/// Abstraction over the Windows desktop icon layer (SysListView32 / FolderView).
/// </summary>
public interface IDesktopSurface
{
    void SetIconsVisible(bool visible);
    bool HasSelectedIcons();
}
