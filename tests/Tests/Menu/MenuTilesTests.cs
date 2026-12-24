using Core.Menu;
using Core.Snacks;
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
        MenuTiles tiles = new(scene.Meters, scene.Hunger, new SnackStock(scene.Store));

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

        Assert.Equal(canFeed, new MenuTiles(scene.Meters, scene.Hunger, new SnackStock(scene.Store)).CanFeed);
    }

    [Fact]
    public void PlayingUntilHeIsHungryDoesNotBringTheNextMealForward()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(5));
        MenuTiles tiles = new(scene.Meters, scene.Hunger, new SnackStock(scene.Store));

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

        Assert.Equal(TimeSpan.FromHours(4), new MenuTiles(scene.Meters, scene.Hunger, new SnackStock(scene.Store)).NextMealIn);
    }

    [Fact]
    public void AWokenDogCanDoTricksAndEatAgain()
    {
        MeterScene scene = new(energy: 0, sinceLastMeal: TimeSpan.FromHours(7));
        MenuTiles tiles = new(scene.Meters, scene.Hunger, new SnackStock(scene.Store));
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
        MenuTiles tiles = new(scene.Meters, scene.Hunger, new SnackStock(scene.Store));

        Assert.True(tiles.CanDoTricks);
        Assert.False(tiles.CanPlay);
        Assert.True(tiles.IsTooHungryToPlay);

        scene.Hunger.Ate();
        Assert.True(tiles.CanPlay);
        Assert.False(tiles.IsTooHungryToPlay);
    }

    [Theory]
    [InlineData(100, 0, false)]
    [InlineData(100, 1, true)]
    [InlineData(0, 1, false)]
    public void SnacksNeedOneInStockAndHimAwake(double energy, int snacks, bool canSnack)
    {
        MeterScene scene = new(energy);
        SnackStock stock = new(scene.Store);
        stock.Add(snacks);
        MenuTiles tiles = new(scene.Meters, scene.Hunger, stock);

        Assert.Equal(canSnack, tiles.CanSnack);
        Assert.Equal(snacks == 0, tiles.IsOutOfSnacks);
    }
}
