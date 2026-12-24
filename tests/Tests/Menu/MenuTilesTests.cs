using Core.Menu;

using Tests.Stats;

namespace Tests.Menu;

public class MenuTilesTests
{
    [Theory]
    [InlineData(100, true, true)]
    [InlineData(20, true, true)]
    [InlineData(19, true, false)]
    [InlineData(0, false, false)]
    public void PlayNeedsEnergyAndTheRestNeedsHimAwake(double energy, bool isUp, bool canPlay)
    {
        MeterScene scene = new(energy);
        MenuTiles tiles = new(scene.Meters, scene.Hunger);

        Assert.Equal(isUp, tiles.IsUp);
        Assert.Equal(canPlay, tiles.CanPlay);
    }

    [Theory]
    [InlineData(100, 5, false)]
    [InlineData(100, 6, true)]
    [InlineData(19, 6, true)]
    [InlineData(0, 6, false)]
    public void FeedNeedsHimHungryAndAwake(double energy, double hoursSinceTheMeal, bool canFeed)
    {
        MeterScene scene = new(energy, sinceLastMeal: TimeSpan.FromHours(hoursSinceTheMeal));

        Assert.Equal(canFeed, new MenuTiles(scene.Meters, scene.Hunger).CanFeed);
    }

    [Fact]
    public void TellsHowLongUntilTheNextMeal()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(2));

        Assert.Equal(TimeSpan.FromHours(4), new MenuTiles(scene.Meters, scene.Hunger).FullFor);
    }

    [Fact]
    public void AWokenDogCanDoEverythingAgain()
    {
        MeterScene scene = new(energy: 0, sinceLastMeal: TimeSpan.FromHours(7));
        MenuTiles tiles = new(scene.Meters, scene.Hunger);
        Assert.False(tiles.IsUp);

        scene.Meters.SetForDebugging(energy: 100, mood: 100);

        Assert.True(tiles.IsUp);
        Assert.True(tiles.CanPlay);
        Assert.True(tiles.CanFeed);
    }
}
