using Core.Pet;

namespace Tests.Pet;

public class FramePixelTests
{
    private static readonly DogWindowDimensions Window = new(192, 192);
    private static readonly Coordinates Dog = new(400, 300);

    [Theory]
    [InlineData(400, 300, 0, 0)]
    [InlineData(591, 491, 95, 95)]
    [InlineData(399, 299, -1, -1)]
    [InlineData(592, 295, 96, -3)]
    public void KnowsThePixelUnderTheCursorEvenOutsideHisFrame(int x, int y, int column, int row)
    {
        Assert.Equal(new FramePixel(column, row), FramePixel.Under(new Coordinates(x, y), Dog, Window, Facing.Left));
    }

    [Fact]
    public void MirrorsTheColumnWhenHeFacesRight()
    {
        Assert.Equal(new FramePixel(95, 0), FramePixel.Under(new Coordinates(400, 300), Dog, Window, Facing.Right));
        Assert.Equal(new FramePixel(-1, 0), FramePixel.Under(new Coordinates(592, 300), Dog, Window, Facing.Right));
    }
}
