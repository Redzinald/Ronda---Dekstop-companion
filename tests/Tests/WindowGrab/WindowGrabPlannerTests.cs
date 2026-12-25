using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.WindowGrab;

using Tests.Play;

namespace Tests.WindowGrab;

public class WindowGrabPlannerTests
{
    private const int Top = FetchScene.StandingTop;

    private static readonly AppWindow Reachable = Window(1, 600, 1100, bottomRow: 25);

    [Fact]
    public void PicksTheNearestWindow()
    {
        AppWindow far = Window(2, 1300, 1700, bottomRow: 25);

        Assert.Equal(1, Plan([far, Reachable])?.Window.Id);
    }

    [Fact]
    public void LeavesWindowsHeMayNotMove()
    {
        Assert.NotNull(Plan([Reachable]));
        Assert.Null(Plan([Reachable with { IsForeground = true }]));
        Assert.Null(Plan([Reachable with { IsMaximized = true }]));
        Assert.Null(Plan([Reachable with { IsTopmost = true }]));
        Assert.Null(Plan([Reachable with { IsAdmin = true }]));
    }

    [Fact]
    public void LeavesFullscreenWindowsAndOnesPartlyOffHisMonitor()
    {
        Assert.Null(Plan([new AppWindow(1, 0, 0, 1920, 1080)]));
        Assert.Null(Plan([new AppWindow(1, 0, 0, 1920, 1032)]));
        Assert.Null(Plan([Reachable with { Left = -50 }]));
        Assert.Null(Plan([Reachable with { Left = 2000, Right = 2500 }]));
    }

    [Fact]
    public void LeavesAWindowAboveHisReach()
    {
        Assert.NotNull(Plan([Window(1, 600, 1100, bottomRow: -9)]));
        Assert.Null(Plan([Window(1, 600, 1100, bottomRow: -12)]));
    }

    [Fact]
    public void LeavesAWindowWhoseCornersAreCovered()
    {
        AppWindow cover = new(2, 500, 700, 1200, 1032, IsForeground: true);

        Assert.Null(Plan([cover, Reachable]));
        Assert.NotNull(Plan([Reachable, cover]));
    }

    [Theory]
    [InlineData(55, ClipNames.WindowBite)]
    [InlineData(35, ClipNames.WindowRearLow)]
    [InlineData(25, ClipNames.WindowRear)]
    [InlineData(-5, ClipNames.WindowJump)]
    public void BitesByTheHeightOfTheWindow(int bottomRow, string clip)
    {
        Assert.Equal(clip, Plan([Window(1, 600, 1100, bottomRow)])?.BiteClip);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void PullsALowWindowBackwardsByItsSide(double walkOffChance)
    {
        WindowGrabPlan? plan = Plan([Window(1, 600, 1100, bottomRow: 80)], walkOffChance);

        Assert.NotNull(plan);
        Assert.Equal(ClipNames.WindowBite, plan.BiteClip);
        Assert.True(plan.Bite.IsOnTheSide);
        Assert.False(plan.Bite.WalksOff);
    }

    [Fact]
    public void WalksOffWithAWindowHeHasNoRoomToPullBackwards()
    {
        AppWindow window = Window(1, 20, 1100, bottomRow: 25);

        Assert.True(Plan([window], walkOffChance: 0, new SpaceWithoutTaskbar(0, 0, 1320, 1032))?.Bite.WalksOff);
        Assert.False(Plan([window], walkOffChance: 0, new SpaceWithoutTaskbar(0, 0, 1900, 1032))?.Bite.WalksOff);
    }

    [Fact]
    public void LeavesAWindowWithNoRoomToWalk()
    {
        Assert.Null(Plan([Window(1, 20, 1100, bottomRow: 25)], home: new SpaceWithoutTaskbar(0, 0, 1130, 1032)));
    }

    private static AppWindow Window(nint id, int left, int right, int bottomRow)
    {
        int bottom = Top + (2 * bottomRow);
        return new AppWindow(id, left, bottom - 500, right, bottom);
    }

    private static WindowGrabPlan? Plan(IReadOnlyList<AppWindow> frontToBack, double walkOffChance = 0.5, SpaceWithoutTaskbar? home = null)
    {
        WindowGrabPlanner planner = new(FetchScene.Clips, new RondaSettings { WindowWalkOffChance = walkOffChance }, new Random(1));
        return planner.Plan(new Coordinates(500, Top), home ?? FetchScene.WorkArea, FetchScene.Window, frontToBack);
    }
}
