using DesktopPeek.Core;

namespace DesktopPeek.Core.Tests;

public class DesktopVisibilityControllerTests
{
    private sealed class FakeDesktopSurface : IDesktopSurface
    {
        public bool IsVisible { get; private set; } = true;
        public bool SelectedIcons { get; set; }
        public int ShowCalls { get; private set; }
        public int HideCalls { get; private set; }

        public bool HasSelectedIcons() => SelectedIcons;

        public void SetIconsVisible(bool visible)
        {
            IsVisible = visible;
            if (visible) ShowCalls++;
            else HideCalls++;
        }
    }

    [Fact]
    public void Initialize_WhenStartHiddenIsTrue_HidesDesktopIcons()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig { StartHidden = true };
        var controller = new DesktopVisibilityController(surface, config);

        controller.Initialize();

        Assert.False(surface.IsVisible);
        Assert.False(controller.AreIconsVisible);
        Assert.Equal(1, surface.HideCalls);
    }

    [Fact]
    public void OnHotkeyPressed_TogglesVisibilityBackAndForth()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig { StartHidden = true };
        var controller = new DesktopVisibilityController(surface, config);
        controller.Initialize();

        controller.OnHotkeyPressed();
        Assert.True(controller.AreIconsVisible);
        Assert.True(surface.IsVisible);

        controller.OnHotkeyPressed();
        Assert.False(controller.AreIconsVisible);
        Assert.False(surface.IsVisible);
    }

    [Fact]
    public void OnDesktopRightClick_WhenEnabled_TogglesVisibilityBackAndForth()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig { StartHidden = true, ShowOnDesktopRightClick = true };
        var controller = new DesktopVisibilityController(surface, config);
        controller.Initialize();

        controller.OnDesktopRightClick();
        Assert.True(controller.AreIconsVisible);
        Assert.Equal(1, surface.ShowCalls);

        // Second right-click on desktop hides icons again
        controller.OnDesktopRightClick();
        Assert.False(controller.AreIconsVisible);
        Assert.Equal(2, surface.HideCalls);
    }

    [Fact]
    public void OnDesktopRightClick_WhenVisibleAndIconSelected_DoesNotHideIcons()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig { StartHidden = true, ShowOnDesktopRightClick = true };
        var controller = new DesktopVisibilityController(surface, config);
        controller.Initialize();

        controller.OnDesktopRightClick();
        Assert.True(controller.AreIconsVisible);

        surface.SelectedIcons = true;
        controller.OnDesktopRightClick();

        Assert.True(controller.AreIconsVisible);
        Assert.Equal(1, surface.HideCalls);
    }

    [Fact]
    public void OnDesktopMiddleClick_WhenEnabled_TogglesVisibility()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig { StartHidden = true, ToggleOnMiddleClick = true };
        var controller = new DesktopVisibilityController(surface, config);
        controller.Initialize();

        controller.OnDesktopMiddleClick();
        Assert.True(controller.AreIconsVisible);

        controller.OnDesktopMiddleClick();
        Assert.False(controller.AreIconsVisible);
    }

    [Fact]
    public void OnIdleTick_WhenVisibleAndElapsedReachesDelay_HidesIcons()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig
        {
            StartHidden = true,
            AutoHideEnabled = true,
            AutoHideSeconds = 15
        };
        var controller = new DesktopVisibilityController(surface, config);
        controller.Initialize();
        controller.OnHotkeyPressed(); // now visible

        controller.OnIdleTick(TimeSpan.FromSeconds(14));
        Assert.True(controller.AreIconsVisible);

        controller.OnIdleTick(TimeSpan.FromSeconds(15));
        Assert.False(controller.AreIconsVisible);
        Assert.False(surface.IsVisible);
    }

    [Fact]
    public void OnIdleTick_WhenAutoHideDisabled_KeepsIconsVisible()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig
        {
            StartHidden = true,
            AutoHideEnabled = false,
            AutoHideSeconds = 10
        };
        var controller = new DesktopVisibilityController(surface, config);
        controller.Initialize();
        controller.OnHotkeyPressed();

        controller.OnIdleTick(TimeSpan.FromMinutes(5));
        Assert.True(controller.AreIconsVisible);
    }

    [Fact]
    public void OnAppExit_AlwaysRestoresIconsVisible()
    {
        var surface = new FakeDesktopSurface();
        var config = new AppConfig { StartHidden = true };
        var controller = new DesktopVisibilityController(surface, config);
        controller.Initialize();
        Assert.False(surface.IsVisible);

        controller.OnAppExit();

        Assert.True(surface.IsVisible);
        Assert.True(controller.AreIconsVisible);
    }
}
