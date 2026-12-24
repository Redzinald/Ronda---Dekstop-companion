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

        Assert.False(hunger.IsFull);
        Assert.Equal(TimeSpan.Zero, hunger.FullFor);
    }

    [Fact]
    public void StaysFullForSixHoursAfterAMeal()
    {
        Hunger hunger = NewHunger();
        hunger.Ate();

        _time.Advance(TimeSpan.FromHours(6) - TimeSpan.FromSeconds(1));
        Assert.True(hunger.IsFull);
        Assert.Equal(TimeSpan.FromSeconds(1), hunger.FullFor);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(hunger.IsFull);
    }

    [Fact]
    public void RemembersTheLastMealAfterARestart()
    {
        NewHunger().Ate();
        _time.Advance(TimeSpan.FromHours(2));

        Hunger afterRestart = NewHunger();

        Assert.Equal(_time.GetUtcNow() - TimeSpan.FromHours(2), _store.Saved.LastMealAt);
        Assert.Equal(TimeSpan.FromHours(4), afterRestart.FullFor);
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

        Assert.False(NewHunger().IsFull);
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
