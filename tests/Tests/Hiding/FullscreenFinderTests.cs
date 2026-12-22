using Core.Ground;
using Core.Hiding;

namespace Tests.Hiding;

public class FullscreenFinderTests
{
    private static readonly MonitorBounds Main = new(0, 0, 1920, 1080);
    private static readonly MonitorBounds Left = new(-1920, 0, 0, 1080);
    private static readonly MonitorBounds[] Both = [Main, Left];

    private static readonly ScreenWindow GameOnMain = new(0, 0, 1920, 1080, IsTopmost: false, IsMaximized: false);
    private static readonly ScreenWindow VideoOnLeft = new(-1920, 0, 0, 1080, IsTopmost: false, IsMaximized: false);
    private static readonly ScreenWindow BrowserMaximizedOnMain = new(-8, -8, 1928, 1040, IsTopmost: false, IsMaximized: true);
    private static readonly ScreenWindow EditorOnLeft = new(-1700, 100, -300, 900, IsTopmost: false, IsMaximized: false);
    private static readonly ScreenWindow TaskbarOnMain = new(0, 1032, 1920, 1080, IsTopmost: true, IsMaximized: false);

    [Fact]
    public void FindsAGameInFrontOnItsMonitor()
    {
        Assert.Equal([Main], FullscreenFinder.Find(Both, [GameOnMain]));
    }

    [Fact]
    public void ADesktopWithNoWindowsIsNotFullscreen()
    {
        Assert.Empty(FullscreenFinder.Find(Both, []));
    }

    [Fact]
    public void AGameBehindABrowserOrEditorOnTheSameMonitorDoesNotCount()
    {
        Assert.Empty(FullscreenFinder.Find(Both, [BrowserMaximizedOnMain, GameOnMain]));
        Assert.Empty(FullscreenFinder.Find(Both, [EditorOnLeft with { Left = 200, Right = 1000 }, GameOnMain]));
    }

    [Fact]
    public void AGameStaysFullscreenWhileYouWorkOnTheOtherMonitor()
    {
        Assert.Equal([Main], FullscreenFinder.Find(Both, [EditorOnLeft, GameOnMain]));
    }

    [Fact]
    public void AMaximizedWindowIsNotFullscreenEvenIfItCoversTheWholeMonitor()
    {
        ScreenWindow maximizedWithHiddenTaskbar = new(-8, -8, 1928, 1088, IsTopmost: false, IsMaximized: true);

        Assert.Empty(FullscreenFinder.Find(Both, [maximizedWithHiddenTaskbar]));
    }

    [Fact]
    public void LooksPastAlwaysOnTopWindowsThatDoNotCoverTheMonitor()
    {
        Assert.Equal([Main], FullscreenFinder.Find(Both, [TaskbarOnMain, GameOnMain]));
    }

    [Fact]
    public void AnAlwaysOnTopFullscreenAppCounts()
    {
        Assert.Equal([Main], FullscreenFinder.Find(Both, [GameOnMain with { IsTopmost = true }, BrowserMaximizedOnMain]));
    }

    [Fact]
    public void FindsAFullscreenAppOnEachMonitor()
    {
        Assert.Equal([Main, Left], FullscreenFinder.Find(Both, [GameOnMain, VideoOnLeft]));
    }

    [Fact]
    public void AWindowAcrossBothMonitorsInFrontKeepsBothFromCounting()
    {
        ScreenWindow across = new(-500, 200, 500, 800, IsTopmost: false, IsMaximized: false);

        Assert.Empty(FullscreenFinder.Find(Both, [across, GameOnMain, VideoOnLeft]));
    }
}
