using Core.Pet;
using Core.Settings;

namespace Tests.Pet;

public class TurningTests
{
    private static readonly DogWindowDimensions Window = new(192, 192);

    private readonly Turning _turning = new(new RondaSettings());

    [Fact]
    public void StartsFacingLeft()
    {
        Assert.Equal(Facing.Left, _turning.Facing);
    }

    [Fact]
    public void FacesTheWayItIsTold()
    {
        _turning.Face(Facing.Right);

        Assert.Equal(Facing.Right, _turning.Facing);
    }

    [Fact]
    public void FacesRightWhenMovedRight()
    {
        _turning.StartFrom(100);

        _turning.Follow(108, Window);

        Assert.Equal(Facing.Right, _turning.Facing);
    }

    [Fact]
    public void IgnoresSmallWiggles()
    {
        _turning.StartFrom(100);

        _turning.Follow(105, Window);
        _turning.Follow(97, Window);

        Assert.Equal(Facing.Left, _turning.Facing);
    }

    [Fact]
    public void TurnsBackWhenMovedLeftAgain()
    {
        _turning.StartFrom(100);
        _turning.Follow(110, Window);

        _turning.Follow(102, Window);

        Assert.Equal(Facing.Left, _turning.Facing);
    }

    [Fact]
    public void TurnsBackSoonAfterALongMove()
    {
        _turning.StartFrom(100);
        _turning.Follow(110, Window);
        _turning.Follow(400, Window);

        _turning.Follow(392, Window);

        Assert.Equal(Facing.Left, _turning.Facing);
    }

    [Fact]
    public void TurnsAfterTheSameDistanceAtAnyDisplayScaling()
    {
        DogWindowDimensions windowAt150Percent = new(288, 288);
        _turning.StartFrom(100);

        _turning.Follow(110, windowAt150Percent);
        Assert.Equal(Facing.Left, _turning.Facing);

        _turning.Follow(112, windowAt150Percent);
        Assert.Equal(Facing.Right, _turning.Facing);
    }

    [Fact]
    public void UsesTheTurnDistanceFromSettings()
    {
        Turning turning = new(new RondaSettings { PixelDiffOnDragTurn = 10 });
        turning.StartFrom(100);

        turning.Follow(110, Window);
        Assert.Equal(Facing.Left, turning.Facing);

        turning.Follow(120, Window);
        Assert.Equal(Facing.Right, turning.Facing);
    }
}
