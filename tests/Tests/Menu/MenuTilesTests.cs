using Core.Menu;
using Core.Stats;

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
    public void FeedNeedsSixHoursSinceTheMealAndHimAwake(double energy, double hoursSinceTheMeal, bool canFeed)
    {
        MeterScene scene = new(energy, sinceLastMeal: TimeSpan.FromHours(hoursSinceTheMeal));

        Assert.Equal(canFeed, new MenuTiles(scene.Meters, scene.Hunger).CanFeed);
    }

    [Fact]
    public void PlayingUntilHeIsHungryDoesNotBringTheNextMealForward()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(5));
        MenuTiles tiles = new(scene.Meters, scene.Hunger);

        for (int i = 0; i < 20; i++)
        {
            scene.Meters.Enjoy(Care.Catch);
        }

        Assert.True(scene.Stats.IsHungry);
        Assert.False(tiles.CanFeed);
        Assert.Equal(TimeSpan.FromHours(1), tiles.NextMealIn);
    }

    [Fact]
    public void TellsHowLongUntilTheNextMeal()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(2));

        Assert.Equal(TimeSpan.FromHours(4), new MenuTiles(scene.Meters, scene.Hunger).NextMealIn);
    }

    [Fact]
    public void AWokenDogCanDoTricksAndEatAgain()
    {
        MeterScene scene = new(energy: 0, sinceLastMeal: TimeSpan.FromHours(7));
        MenuTiles tiles = new(scene.Meters, scene.Hunger);
        Assert.False(tiles.IsUp);

        scene.Meters.SetForDebugging(energy: 100, mood: 100);

        Assert.True(tiles.IsUp);
        Assert.True(tiles.CanDoTricks);
        Assert.True(tiles.CanFeed);
    }

    [Fact]
    public void AHungryDogDoesTricksButWillNotPlay()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(6));
        MenuTiles tiles = new(scene.Meters, scene.Hunger);

        Assert.True(tiles.CanDoTricks);
        Assert.False(tiles.CanPlay);
        Assert.True(tiles.IsTooHungryToPlay);

        scene.Hunger.Ate();
        Assert.True(tiles.CanPlay);
        Assert.False(tiles.IsTooHungryToPlay);
    }
}
