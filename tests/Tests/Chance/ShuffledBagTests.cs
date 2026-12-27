using Core.Chance;
using Core.Duck;

namespace Tests.Chance;

public class ShuffledBagTests
{
    [Fact]
    public void GivesEachOncePerRoundAndNeverTheSameTwiceInARow()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            ShuffledBag<DuckGame> bag = new(new Random(seed));
            List<DuckGame> games = [.. Enumerable.Range(0, 40).Select(_ => bag.Next())];

            Assert.All(games.Chunk(4), round => Assert.Equal(4, round.Distinct().Count()));
            Assert.All(games.Zip(games.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        }
    }
}
