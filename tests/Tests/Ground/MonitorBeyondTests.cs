using Core.Ground;
using Core.Pet;

namespace Tests.Ground;

public class MonitorBeyondTests
{
    private static readonly SpaceWithoutTaskbar Main = FullHdMonitor.WorkArea;

    [Fact]
    public void FindsTheMonitorRightBeyondEitherEdge()
    {
        SpaceWithoutTaskbar left = new(-1920, 0, 1920, 1032);
        SpaceWithoutTaskbar right = new(1920, 0, 1920, 1032);

        Assert.Equal(left, MonitorBeyond.Edge(Main, Facing.Left, [Main, left, right]));
        Assert.Equal(right, MonitorBeyond.Edge(Main, Facing.Right, [Main, left, right]));
    }

    [Fact]
    public void FindsNothingWithOneMonitor()
    {
        Assert.Null(MonitorBeyond.Edge(Main, Facing.Left, [Main]));
        Assert.Null(MonitorBeyond.Edge(Main, Facing.Right, [Main]));
    }

    [Fact]
    public void FindsNothingOnTheSideWithoutAMonitor()
    {
        SpaceWithoutTaskbar right = new(1920, 0, 1920, 1032);

        Assert.Null(MonitorBeyond.Edge(Main, Facing.Left, [Main, right]));
    }

    [Theory]
    [InlineData(1921)]
    [InlineData(2000)]
    [InlineData(1919)]
    public void NeedsTheWorkAreasToTouch(int nextX)
    {
        SpaceWithoutTaskbar next = new(nextX, 0, 1920, 1032);

        Assert.Null(MonitorBeyond.Edge(Main, Facing.Right, [Main, next]));
    }

    [Fact]
    public void ATaskbarAtTheSharedEdgeKeepsThemApart()
    {
        SpaceWithoutTaskbar withTaskbarOnItsRight = new(0, 0, 1872, 1080);
        SpaceWithoutTaskbar right = new(1920, 0, 1920, 1080);

        Assert.Null(MonitorBeyond.Edge(withTaskbarOnItsRight, Facing.Right, [withTaskbarOnItsRight, right]));
    }

    [Theory]
    [InlineData(0, 1032)]
    [InlineData(0, 1080)]
    [InlineData(-400, 1440)]
    [InlineData(1000, 1032)]
    public void JumpsWhenTheNextMonitorCoversHisFloorHeight(int y, int height)
    {
        SpaceWithoutTaskbar next = new(1920, y, 1920, height);

        Assert.Equal(next, MonitorBeyond.Edge(Main, Facing.Right, [Main, next]));
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(1032, 1080)]
    [InlineData(1500, 1080)]
    [InlineData(-1080, 1032)]
    public void DoesNotJumpWhenTheNextMonitorMissesHisFloorHeight(int y, int height)
    {
        SpaceWithoutTaskbar next = new(1920, y, 1920, height);

        Assert.Null(MonitorBeyond.Edge(Main, Facing.Right, [Main, next]));
    }

    [Theory]
    [InlineData(0, 1032, 500, 518)]
    [InlineData(0, 1080, 1014, 1032)]
    [InlineData(400, 1032, 400, 418)]
    public void FindsTheMonitorBesideASpanItCovers(int y, int height, double top, double bottom)
    {
        SpaceWithoutTaskbar next = new(1920, y, 1920, height);

        Assert.Equal(next, MonitorBeyond.Edge(Main, Facing.Right, [Main, next], top, bottom));
    }

    [Theory]
    [InlineData(0, 1000, 1014, 1032)]
    [InlineData(400, 1032, 399, 417)]
    [InlineData(1032, 1032, 1014, 1032)]
    public void FindsNothingBesideASpanItDoesNotCover(int y, int height, double top, double bottom)
    {
        SpaceWithoutTaskbar next = new(1920, y, 1920, height);

        Assert.Null(MonitorBeyond.Edge(Main, Facing.Right, [Main, next], top, bottom));
    }

    [Fact]
    public void PicksTheStackedMonitorThatCoversHisFloor()
    {
        SpaceWithoutTaskbar upper = new(1920, -1080, 1920, 1080);
        SpaceWithoutTaskbar lower = new(1920, 0, 1920, 1080);

        Assert.Equal(lower, MonitorBeyond.Edge(Main, Facing.Right, [upper, Main, lower]));
    }
}