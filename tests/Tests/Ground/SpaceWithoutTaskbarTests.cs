using Core.Ground;
using Core.Pet;

using static Tests.Pet.DogAtTwoTimes;

namespace Tests.Ground;

public class SpaceWithoutTaskbarTests
{
    [Theory]
    [InlineData(Facing.Left, 200)]
    [InlineData(Facing.Right, 608)]
    public void KnowsHowFarHeCanGoEachWay(Facing facing, int room)
    {
        SpaceWithoutTaskbar workArea = new(100, 0, 1000, 500);

        Assert.Equal(room, workArea.RoomToward(facing, 300, Window));
    }
}
