using Core.Pet;

namespace Tests.Pet;

public class CoordinatesTests
{
    [Fact]
    public void AddsAndSubtractsXAndYSeparately()
    {
        Coordinates a = new(10, 20);
        Coordinates b = new(3, 5);

        Assert.Equal(new Coordinates(13, 25), a + b);
        Assert.Equal(new Coordinates(7, 15), a - b);
    }

    [Fact]
    public void MultipliesAndRoundsToWholePixels()
    {
        Assert.Equal(new Coordinates(-3, -31), new Coordinates(-8, -85) * 0.37);
    }
}
