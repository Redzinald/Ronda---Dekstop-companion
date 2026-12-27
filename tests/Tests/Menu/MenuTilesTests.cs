using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Settings;
using Core.Shop;
using Core.Snacks;
using Core.Stats;

using Tests.Stats;

namespace Tests.Menu;

public class MenuTilesTests
{
    [Fact]
    public void PlayNeedsABallFromTheShop()
    {
        MeterScene scene = new();
        ToyBox toys = new(scene.Store, new Bones(scene.Store), new RondaSettings());
        MenuTiles tiles = new(scene.Meters, scene.Hunger, new SnackStock(scene.Store), toys);
        Assert.True(tiles.HasNoToy);
        Assert.False(tiles.CanPlay);

        _ = scene.Store.Change(memory => memory with { Bones = 5 });
        toys = new(scene.Store, new Bones(scene.Store), new RondaSettings());
        tiles = new(scene.Meters, scene.Hunger, new SnackStock(scene.Store), toys);
        toys.Buy(Toy.TennisBall);

        Assert.False(tiles.HasNoToy);
        Assert.True(tiles.CanPlay);
    }

    [Theory]
    [InlineData(100, true, true)]
    [InlineData(20, true, true)]
    [InlineData(19, true, false)]
    [InlineData(0, false, false)]
    public void PlayNeedsEnergyAndTheRestNeedsHimAwake(double energy, bool isUp, bool canPlay)
    {
        MeterScene scene = new(energy);
        MenuTiles tiles = Tiles(scene, new SnackStock(scene.Store));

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

        Assert.Equal(canFeed, Tiles(scene, new SnackStock(scene.Store)).CanFeed);
    }

    [Fact]
    public void PlayingUntilHeIsHungryDoesNotBringTheNextMealForward()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(5));
        MenuTiles tiles = Tiles(scene, new SnackStock(scene.Store));

        for (int i = 0; i < 40; i++)
        {
            scene.Meters.Enjoy(Care.Catch);
        }

        Assert.True(scene.Stats.IsHungry);
        Assert.False(tiles.CanFeed);
        Assert.Equal(TimeSpan.FromHours(1), tiles.NextMealIn);
    }

    [Fact]
    public void FeedUnlocksBeforeHeIsHungry()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(6));
        MenuTiles tiles = Tiles(scene, new SnackStock(scene.Store));

        Assert.True(tiles.CanFeed);
        Assert.True(tiles.CanPlay);
        Assert.False(scene.Stats.IsHungry);
    }

    [Fact]
    public void TellsHowLongUntilTheNextMeal()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(2));

        Assert.Equal(TimeSpan.FromHours(4), Tiles(scene, new SnackStock(scene.Store)).NextMealIn);
    }

    [Fact]
    public void AWokenDogCanDoTricksAndEatAgain()
    {
        MeterScene scene = new(energy: 0, sinceLastMeal: TimeSpan.FromHours(6));
        MenuTiles tiles = Tiles(scene, new SnackStock(scene.Store));
        Assert.False(tiles.IsUp);

        scene.Meters.SetForDebugging(energy: 100, mood: 100);

        Assert.True(tiles.IsUp);
        Assert.True(tiles.CanDoTricks);
        Assert.True(tiles.CanFeed);
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(19, false)]
    [InlineData(0, false)]
    public void PlayAndTricksNeedTwentyFood(int food, bool isUpForIt)
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(8 * (100 - food) / 100.0));
        MenuTiles tiles = Tiles(scene, new SnackStock(scene.Store));

        Assert.Equal(food, scene.Stats.Food);
        Assert.Equal(isUpForIt, tiles.CanDoTricks);
        Assert.Equal(isUpForIt, tiles.CanPlay);
        Assert.Equal(!isUpForIt, tiles.IsTooHungryToPlay);

        scene.Hunger.Ate();
        Assert.True(tiles.CanDoTricks);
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
        MenuTiles tiles = Tiles(scene, stock);

        Assert.Equal(canSnack, tiles.CanSnack);
        Assert.Equal(snacks == 0, tiles.IsOutOfSnacks);
    }

    private static MenuTiles Tiles(MeterScene scene, SnackStock snacks)
    {
        _ = scene.Store.Change(memory => memory with { ToysBought = [Toy.TennisBall] });
        return new MenuTiles(scene.Meters, scene.Hunger, snacks, new ToyBox(scene.Store, new Bones(scene.Store), new RondaSettings()));
    }
}
