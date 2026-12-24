using Core.Pet;

namespace Tests.Pet;

public class FacingGeometryTests
{
    [Theory]
    [InlineData(Facing.Left, -1)]
    [InlineData(Facing.Right, 1)]
    public void PointsTheWayHeFaces(Facing facing, int sign)
    {
        Assert.Equal(sign, facing.Sign());
    }

    [Theory]
    [InlineData(Facing.Left, 16, 0, 16)]
    [InlineData(Facing.Right, 16, 0, 80)]
    [InlineData(Facing.Left, 16, 9, 16)]
    [InlineData(Facing.Right, 16, 9, 71)]
    public void MirrorsASpotInTheFrameWhenHeFacesRight(Facing facing, double left, double width, double expected)
    {
        Assert.Equal(expected, facing.InFrame(left, width));
    }
}
