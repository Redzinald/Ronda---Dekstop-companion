using Core.Pet;

namespace Tests.Pet;

public class BodyShapeTests
{
    private static readonly BodyShape DiagonalShape = new(2, [true, false, false, true]);
    private static readonly Coordinates WindowPosition = new(100, 100);
    private static readonly DogWindowDimensions Window = new(4, 4);

    [Theory]
    [InlineData(100, 100)]
    [InlineData(101, 101)]
    [InlineData(103, 103)]
    public void CatchesTheMouseOnHisBody(int x, int y)
    {
        Assert.True(DiagonalShape.CatchesMouse(new Coordinates(x, y), WindowPosition, Window, Facing.Left, isDragged: false));
    }

    [Theory]
    [InlineData(103, 100)]
    [InlineData(100, 103)]
    [InlineData(102, 101)]
    public void LetsClicksThroughOnTheTransparentParts(int x, int y)
    {
        Assert.False(DiagonalShape.CatchesMouse(new Coordinates(x, y), WindowPosition, Window, Facing.Left, isDragged: false));
    }

    [Theory]
    [InlineData(103, 100, true)]
    [InlineData(100, 103, true)]
    [InlineData(100, 100, false)]
    [InlineData(103, 103, false)]
    public void UsesTheMirroredShapeWhenFacingRight(int x, int y, bool catches)
    {
        Assert.Equal(catches, DiagonalShape.CatchesMouse(new Coordinates(x, y), WindowPosition, Window, Facing.Right, isDragged: false));
    }

    [Theory]
    [InlineData(99, 100)]
    [InlineData(100, 99)]
    [InlineData(104, 103)]
    [InlineData(103, 104)]
    public void LetsClicksThroughOutsideHisWindow(int x, int y)
    {
        Assert.False(DiagonalShape.CatchesMouse(new Coordinates(x, y), WindowPosition, Window, Facing.Left, isDragged: false));
    }

    [Fact]
    public void KeepsCatchingTheMouseWhileDragged()
    {
        Assert.True(DiagonalShape.CatchesMouse(new Coordinates(0, 0), WindowPosition, Window, Facing.Left, isDragged: true));
    }
}
