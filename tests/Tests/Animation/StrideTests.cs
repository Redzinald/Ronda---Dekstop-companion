using Core.Animation;
using Core.Pet;

namespace Tests.Animation;

public class StrideTests
{
    private static readonly DogWindowDimensions Window = new(192, 192);

    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.WalkLoop] = new(3, Moves: [1, 2, 3]),
    });

    [Fact]
    public void AFrameMovesHimOnlyOnceItEnds()
    {
        Stride stride = new(Clips);
        stride.Begin(500, Facing.Right);

        stride.Step(ClipNames.WalkLoop, 0);
        Assert.Equal(0, stride.Moved);
        Assert.Equal(1, stride.MovedWhenFrameEnds);

        stride.Step(ClipNames.WalkLoop, 1);
        Assert.Equal(1, stride.Moved);
        Assert.Equal(3, stride.MovedWhenFrameEnds);
    }

    [Theory]
    [InlineData(Facing.Right, 506)]
    [InlineData(Facing.Left, 494)]
    public void MovesTheWayHeFacesAtTheWindowScale(Facing direction, int expectedX)
    {
        Stride stride = new(Clips);
        stride.Begin(500, direction);

        Assert.Equal(expectedX, stride.XAfter(3, Window));
    }

    [Fact]
    public void BeginningAgainForgetsTheLastWalk()
    {
        Stride stride = new(Clips);
        stride.Begin(500, Facing.Right);
        stride.Step(ClipNames.WalkLoop, 0);
        stride.Step(ClipNames.WalkLoop, 1);

        stride.Begin(100, Facing.Left);
        stride.Step(ClipNames.WalkLoop, 2);

        Assert.Equal(0, stride.Moved);
        Assert.Equal(Facing.Left, stride.Direction);
        Assert.Equal(100, stride.XAfter(stride.Moved, Window));
    }
}