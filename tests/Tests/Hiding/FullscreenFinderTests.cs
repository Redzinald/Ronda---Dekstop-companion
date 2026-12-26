using Core.Ground;
using Core.Hiding;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Hiding;

public class FullscreenFinderTests
{
    private static readonly MonitorBounds Main = new(0, 0, 1920, 1080);
    private static readonly MonitorBounds Left = new(-1920, 0, 0, 1080);

    private static readonly ScreenWindow GameOnMain = new(0, 0, 1920, 1080, IsTopmost: false, IsMaximized: false, ProcessId: 1);
    private static readonly ScreenWindow VideoOnLeft = new(-1920, 0, 0, 1080, IsTopmost: false, IsMaximized: false, ProcessId: 2);
    private static readonly ScreenWindow BrowserMaximizedOnMain = new(-8, -8, 1928, 1040, IsTopmost: false, IsMaximized: true, ProcessId: 3);
    private static readonly ScreenWindow EditorOnLeft = new(-1700, 100, -300, 900, IsTopmost: false, IsMaximized: false, ProcessId: 4);
    private static readonly ScreenWindow TaskbarOnMain = new(0, 1032, 1920, 1080, IsTopmost: true, IsMaximized: false, ProcessId: 5);
    private static readonly ScreenWindow BrowserFullscreenOnMain = new(0, 0, 1920, 1080, IsTopmost: false, IsMaximized: false, ProcessId: 6);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeForegroundApp _screen = new() { Monitors = [Main, Left], PlayingSound = [1, 2, 3, 4, 5] };
    private readonly FullscreenFinder _finder;

    public FullscreenFinderTests()
    {
        _finder = new FullscreenFinder(_screen, new RondaSettings(), _time);
    }

    [Fact]
    public void FindsAGameInFrontOnItsMonitor()
    {
        Assert.Equal([Main], Find(GameOnMain));
    }

    [Fact]
    public void ADesktopWithNoWindowsIsNotFullscreen()
    {
        Assert.Empty(Find());
    }

    [Fact]
    public void AGameBehindABrowserOrEditorOnTheSameMonitorDoesNotCount()
    {
        Assert.Empty(Find(BrowserMaximizedOnMain, GameOnMain));
        Assert.Empty(Find(EditorOnLeft with { Left = 200, Right = 1000 }, GameOnMain));
    }

    [Fact]
    public void AGameStaysFullscreenWhileYouWorkOnTheOtherMonitor()
    {
        Assert.Equal([Main], Find(EditorOnLeft, GameOnMain));
    }

    [Fact]
    public void AMaximizedWindowIsNotFullscreenEvenIfItCoversTheWholeMonitor()
    {
        ScreenWindow maximizedWithHiddenTaskbar = new(-8, -8, 1928, 1088, IsTopmost: false, IsMaximized: true, ProcessId: 3);

        Assert.Empty(Find(maximizedWithHiddenTaskbar));
    }

    [Fact]
    public void ABrowserThatWentFullscreenFromMaximizedCountsThoughItStillSaysMaximized()
    {
        Assert.Equal([Main], Find(GameOnMain with { IsMaximized = true, HasFrame = false }));
    }

    [Fact]
    public void LooksPastAlwaysOnTopWindowsThatDoNotCoverTheMonitor()
    {
        Assert.Equal([Main], Find(TaskbarOnMain, GameOnMain));
    }

    [Fact]
    public void AnAlwaysOnTopFullscreenAppCounts()
    {
        Assert.Equal([Main], Find(GameOnMain with { IsTopmost = true }, BrowserMaximizedOnMain));
    }

    [Fact]
    public void FindsAFullscreenAppOnEachMonitor()
    {
        Assert.Equal([Main, Left], Find(GameOnMain, VideoOnLeft));
    }

    [Fact]
    public void AWindowAcrossBothMonitorsInFrontKeepsBothFromCounting()
    {
        ScreenWindow across = new(-500, 200, 500, 800, IsTopmost: false, IsMaximized: false, ProcessId: 4);

        Assert.Empty(Find(across, GameOnMain, VideoOnLeft));
    }

    [Fact]
    public void AFullscreenAppPlayingNoSoundDoesNotCount()
    {
        Assert.Empty(Find(BrowserFullscreenOnMain));
    }

    [Fact]
    public void AFullscreenAppCountsOnceItStartsPlayingSound()
    {
        Assert.Empty(Find(BrowserFullscreenOnMain));

        _ = _screen.PlayingSound.Add(BrowserFullscreenOnMain.ProcessId);

        Assert.Equal([Main], Find(BrowserFullscreenOnMain));
    }

    [Fact]
    public void AFullscreenAppStillCountsForFiveSecondsAfterItGoesQuiet()
    {
        Assert.Equal([Main], Find(GameOnMain));
        _ = _screen.PlayingSound.Remove(GameOnMain.ProcessId);

        _time.Advance(TimeSpan.FromSeconds(5));
        Assert.Equal([Main], Find(GameOnMain));

        _time.Advance(TimeSpan.FromSeconds(0.1));
        Assert.Empty(Find(GameOnMain));
    }

    [Fact]
    public void ForgetsItsSoundOnceItLeavesFullscreen()
    {
        Assert.Equal([Main], Find(GameOnMain));
        _ = _screen.PlayingSound.Remove(GameOnMain.ProcessId);

        Assert.Empty(Find(GameOnMain with { IsMaximized = true }));
        Assert.Empty(Find(GameOnMain));
    }

    [Fact]
    public void AsksAboutSoundOnlyForFullscreenApps()
    {
        _ = Find(EditorOnLeft, BrowserMaximizedOnMain);
        Assert.Equal(0, _screen.SoundAsked);

        _ = Find(GameOnMain, VideoOnLeft);
        Assert.Equal(2, _screen.SoundAsked);
    }

    private IReadOnlyList<MonitorBounds> Find(params ScreenWindow[] frontToBack)
    {
        _screen.WindowsFrontToBack = frontToBack;
        return _finder.Find();
    }
}
