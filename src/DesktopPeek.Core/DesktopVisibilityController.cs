namespace DesktopPeek.Core;

/// <summary>
/// State machine controlling desktop icon visibility, triggers, and screensaver-like auto-hide.
/// </summary>
public sealed class DesktopVisibilityController
{
    private readonly IDesktopSurface _surface;
    private readonly AppConfig _config;

    public bool AreIconsVisible { get; private set; } = true;

    public event Action<bool>? VisibilityChanged;

    public DesktopVisibilityController(IDesktopSurface surface, AppConfig config)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public void Initialize()
    {
        SetVisible(!_config.StartHidden);
    }

    public void SetVisible(bool visible)
    {
        AreIconsVisible = visible;
        _surface.SetIconsVisible(visible);
        VisibilityChanged?.Invoke(visible);
    }

    public void OnHotkeyPressed()
    {
        SetVisible(!AreIconsVisible);
    }

    public void OnDesktopRightClick()
    {
        if (!_config.ShowOnDesktopRightClick)
            return;

        if (AreIconsVisible && _surface.HasSelectedIcons())
            return;

        SetVisible(!AreIconsVisible);
    }

    public void OnDesktopMiddleClick()
    {
        if (!_config.ToggleOnMiddleClick)
            return;

        SetVisible(!AreIconsVisible);
    }

    public void OnDesktopDoubleClick()
    {
        if (!_config.ToggleOnDoubleClick)
            return;

        SetVisible(!AreIconsVisible);
    }

    public void OnIdleTick(TimeSpan timeSinceLastInput)
    {
        if (!AreIconsVisible || !_config.AutoHideEnabled)
            return;

        var threshold = TimeSpan.FromSeconds(Math.Max(3, _config.AutoHideSeconds));
        if (timeSinceLastInput >= threshold)
        {
            SetVisible(false);
        }
    }

    public void OnAppExit()
    {
        SetVisible(true);
    }
}
