using DesktopPeek.Core;

namespace DesktopPeek.Core.Tests;

public class DesktopWindowClassifierTests
{
    [Theory]
    [InlineData("Progman", true)]
    [InlineData("WorkerW", true)]
    [InlineData("SHELLDLL_DefView", true)]
    [InlineData("SysListView32", true)]
    [InlineData("Shell_TrayWnd", false)]
    [InlineData("Chrome_WidgetWin_1", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsDesktopWindowClass_IdentifiesDesktopClassesAccurately(string? className, bool expected)
    {
        Assert.Equal(expected, DesktopWindowClassifier.IsDesktopWindowClass(className));
    }
}
