using Core.Duck;

namespace Tests.Duck;

public class DuckGameBagTests
{
    [Fact]
    public void PlaysEveryGameOncePerRoundAndNeverTheSameTwiceInARow()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            DuckGameBag bag = new(new Random(seed));
            List<DuckGame> games = [.. Enumerable.Range(0, 40).Select(_ => bag.Next())];

            Assert.All(games.Chunk(4), round => Assert.Equal(4, round.Distinct().Count()));
            Assert.All(games.Zip(games.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        }
    }
}
