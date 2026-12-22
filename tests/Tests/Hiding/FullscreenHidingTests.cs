using Core.Animation;
using Core.DragAndDrop;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using Tests.Sound;

namespace Tests.Hiding;

public class FullscreenHidingTests
{
    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(4),
    });

    private static readonly MonitorBounds LeftMonitor = new(-1920, 0, 0, 1080);
    private static readonly Coordinates OnMain = new(900, 900);
    private static readonly Coordinates OnLeft = new(-900, 900);

    private readonly FakeForegroundApp _foreground = new();
    private readonly PetStateMachine _pet = new();
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;

    public FullscreenHidingTests()
    {
        RondaSettings settings = new();
        FakeTimeProvider time = new();
        ClipPlayer player = new(Clips, settings, new Random(1));
        GrabAndDrop grabAndDrop = new(_pet, new Drag(new Turning(settings), time, settings), new Fall(time, settings), player, Clips, time, settings);
        _menu = new PetMenu(grabAndDrop, _pet, settings);
        _hiding = new FullscreenHiding(_foreground, _pet, _menu);
    }

    [Fact]
    public void ShowsWhenNothingIsFullscreen()
    {
        _hiding.Check(OnMain);

        Assert.False(_hiding.IsHidden);
    }

    [Fact]
    public void HidesWhileAFullscreenAppIsInFrontOnHisMonitorAndComesBackAfter()
    {
        _foreground.FullscreenMonitors = [FakeForegroundApp.MainMonitor];
        _hiding.Check(OnMain);
        Assert.True(_hiding.IsHidden);

        _foreground.FullscreenMonitors = [];
        _hiding.Check(OnMain);
        Assert.False(_hiding.IsHidden);
    }

    [Fact]
    public void StaysWhenTheFullscreenAppIsOnAnotherMonitor()
    {
        _menu.Open();
        _foreground.FullscreenMonitors = [FakeForegroundApp.MainMonitor];

        _hiding.Check(OnLeft);

        Assert.False(_hiding.IsHidden);
        Assert.True(_menu.IsOpen);
    }

    [Fact]
    public void HidesWhenHeIsMovedOntoTheFullscreenMonitor()
    {
        _foreground.FullscreenMonitors = [LeftMonitor];
        _hiding.Check(OnMain);
        Assert.False(_hiding.IsHidden);

        _hiding.Check(OnLeft);
        Assert.True(_hiding.IsHidden);
    }

    [Fact]
    public void TellsWhenHeHidesOrTheFullscreenMonitorChanges()
    {
        int changes = 0;
        _hiding.Changed += () => changes++;

        _hiding.Check(OnMain);
        _foreground.FullscreenMonitors = [FakeForegroundApp.MainMonitor];
        _hiding.Check(OnMain);
        _hiding.Check(OnMain);
        _foreground.FullscreenMonitors = [LeftMonitor];
        _hiding.Check(OnMain);
        _hiding.Check(OnMain);
        _foreground.FullscreenMonitors = [];
        _hiding.Check(OnMain);

        Assert.Equal(3, changes);
    }

    [Fact]
    public void ClosesHisMenuAtOnceWhenHiding()
    {
        _menu.Open();

        _foreground.FullscreenMonitors = [FakeForegroundApp.MainMonitor];
        _hiding.Check(OnMain);

        Assert.False(_menu.IsOpen);
        Assert.True(_menu.IsHidden);
    }

    [Fact]
    public void StaysWhileHeld()
    {
        _pet.Handle(PetEvent.DragStarted);
        _foreground.FullscreenMonitors = [FakeForegroundApp.MainMonitor];

        _hiding.Check(OnMain);
        Assert.False(_hiding.IsHidden);

        _pet.Handle(PetEvent.Dropped);
        _hiding.Check(OnMain);
        Assert.True(_hiding.IsHidden);
    }

    [Fact]
    public void CoversOnlyTheFullscreenMonitor()
    {
        _foreground.FullscreenMonitors = [LeftMonitor];
        _hiding.Check(OnMain);

        Assert.True(_hiding.Covers(OnLeft));
        Assert.True(_hiding.Covers(new Coordinates(-1, 0)));
        Assert.False(_hiding.Covers(new Coordinates(0, 0)));
        Assert.False(_hiding.Covers(OnMain));
    }

    [Fact]
    public void LeavesOutTheFullscreenMonitorsWorkArea()
    {
        SpaceWithoutTaskbar main = new(0, 0, 1920, 1032);
        SpaceWithoutTaskbar left = new(-1920, 0, 1920, 1032);

        Assert.Equal([main, left], _hiding.WithoutFullscreen([main, left]));

        _foreground.FullscreenMonitors = [LeftMonitor];
        _hiding.Check(OnMain);

        Assert.Equal([main], _hiding.WithoutFullscreen([main, left]));
    }

    [Fact]
    public void HidesOnEveryMonitorWithAFullscreenApp()
    {
        SpaceWithoutTaskbar main = new(0, 0, 1920, 1032);
        SpaceWithoutTaskbar left = new(-1920, 0, 1920, 1032);
        _foreground.FullscreenMonitors = [FakeForegroundApp.MainMonitor, LeftMonitor];

        _hiding.Check(OnLeft);

        Assert.True(_hiding.IsHidden);
        Assert.True(_hiding.Covers(OnMain));
        Assert.Empty(_hiding.WithoutFullscreen([main, left]));
    }

    [Fact]
    public void DoesNotTellAgainWhenTheSameMonitorsComeInAnotherOrder()
    {
        _foreground.FullscreenMonitors = [FakeForegroundApp.MainMonitor, LeftMonitor];
        _hiding.Check(OnMain);
        int changes = 0;
        _hiding.Changed += () => changes++;

        _foreground.FullscreenMonitors = [LeftMonitor, FakeForegroundApp.MainMonitor];
        _hiding.Check(OnMain);

        Assert.Equal(0, changes);
    }
}
