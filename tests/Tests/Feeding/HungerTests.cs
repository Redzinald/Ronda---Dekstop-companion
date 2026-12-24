using Microsoft.Extensions.Time.Testing;

using Core.Clothes;
using Core.Feeding;
using Core.Pet;
using Core.Settings;

using Tests.Pet;

namespace Tests.Feeding;

public class HungerTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
    private readonly FakePetMemoryStore _store = new();
    private readonly RondaSettings _settings = new();

    private Hunger NewHunger() => new(_store, _time, _settings);

    [Fact]
    public void IsHungryIfHeHasNeverEaten()
    {
        Hunger hunger = NewHunger();

        Assert.True(hunger.IsMealDue);
        Assert.Equal(TimeSpan.Zero, hunger.NextMealIn);
    }

    [Fact]
    public void TheNextMealIsSixHoursAfterTheLast()
    {
        Hunger hunger = NewHunger();
        hunger.Ate();

        _time.Advance(TimeSpan.FromHours(6) - TimeSpan.FromSeconds(1));
        Assert.False(hunger.IsMealDue);
        Assert.Equal(TimeSpan.FromSeconds(1), hunger.NextMealIn);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(hunger.IsMealDue);
    }

    [Fact]
    public void RemembersTheLastMealAfterARestart()
    {
        NewHunger().Ate();
        _time.Advance(TimeSpan.FromHours(2));

        Hunger afterRestart = NewHunger();

        Assert.Equal(_time.GetUtcNow() - TimeSpan.FromHours(2), _store.Saved.LastMealAt);
        Assert.Equal(TimeSpan.FromHours(4), afterRestart.NextMealIn);
    }

    [Fact]
    public void UsingFoodMakesHimHungrySoonerButTheNextMealNoEarlier()
    {
        Hunger hunger = NewHunger();
        hunger.Ate();

        hunger.UseFood(10);
        hunger.UseFood(15);

        Assert.Equal(TimeSpan.FromHours(4.5), hunger.HungryIn);
        Assert.Equal(TimeSpan.FromHours(6), hunger.NextMealIn);

        _time.Advance(TimeSpan.FromHours(4.5));
        Assert.Equal(TimeSpan.Zero, hunger.HungryIn);
        Assert.False(hunger.IsMealDue);
    }

    [Fact]
    public void RemembersTheFoodHeUsedAfterARestart()
    {
        Hunger hunger = NewHunger();
        hunger.Ate();
        hunger.UseFood(50);

        Assert.Equal(TimeSpan.FromHours(3), NewHunger().HungryIn);
    }

    [Fact]
    public void AMealFillsHimUpAgainAfterHeUsedFood()
    {
        Hunger hunger = NewHunger();
        hunger.Ate();
        hunger.UseFood(50);
        _time.Advance(TimeSpan.FromHours(6));

        hunger.Ate();

        Assert.Equal(TimeSpan.FromHours(6), hunger.HungryIn);
    }

    [Fact]
    public void UsingFoodNeverMovesTheTimeHeGotHungryIntoThePast()
    {
        Hunger hunger = NewHunger();
        hunger.UseFood(10);
        Assert.Null(hunger.HungryAt);

        hunger.Ate();
        _time.Advance(TimeSpan.FromHours(5.9));
        DateTimeOffset gotHungry = _time.GetUtcNow();
        hunger.UseFood(10);
        Assert.Equal(gotHungry, hunger.HungryAt);

        _time.Advance(TimeSpan.FromHours(1));
        hunger.UseFood(10);
        Assert.Equal(gotHungry, hunger.HungryAt);
    }

    [Fact]
    public void ASnackKeepsHimFullLongerButTheNextMealComesNoLater()
    {
        Hunger hunger = NewHunger();
        hunger.Ate();
        _time.Advance(TimeSpan.FromHours(3));

        hunger.AddFood(10);

        Assert.Equal(TimeSpan.FromHours(3.6), hunger.HungryIn);
        Assert.Equal(TimeSpan.FromHours(3), hunger.NextMealIn);
        Assert.Equal(TimeSpan.FromHours(3.6), NewHunger().HungryIn);
    }

    [Fact]
    public void SnacksNeverMakeHimMoreThanFull()
    {
        Hunger hunger = NewHunger();
        hunger.Ate();
        _time.Advance(TimeSpan.FromMinutes(10));

        hunger.AddFood(10);
        hunger.AddFood(10);

        Assert.Equal(TimeSpan.FromHours(6), hunger.HungryIn);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASnackCountsFromNowWhenHeIsHungry(bool hasEatenBefore)
    {
        Hunger hunger = NewHunger();
        if (hasEatenBefore)
        {
            hunger.Ate();
            _time.Advance(TimeSpan.FromHours(20));
        }

        hunger.AddFood(10);

        Assert.Equal(TimeSpan.FromHours(0.6), hunger.HungryIn);
        Assert.True(hunger.IsMealDue);
    }

    [Fact]
    public void KeepsHisClothesWhenHeEats()
    {
        Hunger hunger = NewHunger();
        _store.Save(new PetMemory { Wears = [new ClothesItem(ClothesPiece.Collar)] });

        hunger.Ate();

        Assert.Equal([new ClothesItem(ClothesPiece.Collar)], _store.Saved.Wears);
    }

    [Fact]
    public void IsHungryIfTheClockWentBackBeforeHisLastMeal()
    {
        _store.Save(new PetMemory { LastMealAt = _time.GetUtcNow() + TimeSpan.FromDays(2) });

        Assert.True(NewHunger().IsMealDue);
    }

    [Fact]
    public void KnowsHowLongHeWasHungryInAStretchOfTime()
    {
        DateTimeOffset now = _time.GetUtcNow();
        Hunger hunger = NewHunger();
        Assert.Equal(TimeSpan.FromHours(3), hunger.HungryBetween(now, now + TimeSpan.FromHours(3)));

        hunger.Ate();

        Assert.Equal(now + TimeSpan.FromHours(6), hunger.HungryAt);
        Assert.Equal(TimeSpan.Zero, hunger.HungryBetween(now, now + TimeSpan.FromHours(5)));
        Assert.Equal(TimeSpan.FromHours(1), hunger.HungryBetween(now, now + TimeSpan.FromHours(7)));
        Assert.Equal(TimeSpan.FromHours(1), hunger.HungryBetween(now + TimeSpan.FromHours(7), now + TimeSpan.FromHours(8)));
    }
}
