using Core.Clothes;
using Core.Pet;
using Core.Stats;

namespace Tests.Stats;

public class MetersTests
{
    private const int Decimals = 6;
    private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);

    [Fact]
    public void StartsRestedAndHappyOnTheDayHeCame()
    {
        MeterScene scene = new();
        scene.Store.Save(new PetMemory());
        scene.Open();

        Assert.Equal(100, scene.Meters.Energy);
        Assert.Equal(70, scene.Meters.Mood);
        Assert.Equal(0, scene.Meters.Bond);
        Assert.Equal(new DateOnly(2026, 12, 24), scene.Meters.CameOn);
        Assert.Null(scene.Meters.LastCare);
    }

    [Fact]
    public void RemembersTheDayHeCameFromTheFirstStepOn()
    {
        MeterScene scene = new();
        scene.Store.Save(new PetMemory());
        scene.Open();
        scene.Meters.Step();

        scene.Time.Advance(TimeSpan.FromDays(3));
        scene.Open();

        Assert.Equal(new DateOnly(2026, 12, 24), scene.Meters.CameOn);
        Assert.Equal(4, scene.Stats.DaysTogether);
    }

    [Fact]
    public void GetsTiredSlowlyWhileYouUseThePc()
    {
        MeterScene scene = new();

        scene.Run(TenMinutes);

        Assert.Equal(97, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void StopsGettingTiredThreeMinutesAfterYourLastInput()
    {
        MeterScene scene = new();

        scene.Run(TenMinutes, userIsActive: false);

        Assert.InRange(scene.Meters.Energy, 100 - (3 * 0.3) - 0.01, 100 - (3 * 0.3) + 0.01);
    }

    [Fact]
    public void WalkingCostsExtra()
    {
        MeterScene scene = new();
        scene.Pet.Handle(PetEvent.WanderDue);

        scene.Run(TenMinutes);

        Assert.Equal(95, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void RestsWhileHeSleepsButNotWhileHeOnlyLiesDown()
    {
        MeterScene scene = new(energy: 50);
        scene.Pet.Handle(PetEvent.RestStarted);
        scene.Run(TimeSpan.FromMinutes(1));
        Assert.Equal(49.7, scene.Meters.Energy, Decimals);

        scene.Pet.Handle(PetEvent.FellAsleep);
        scene.Run(TimeSpan.FromMinutes(3));
        Assert.Equal(79.7, scene.Meters.Energy, Decimals);

        scene.Run(TenMinutes);
        Assert.Equal(100, scene.Meters.Energy);
    }

    [Fact]
    public void KeepsHisEnergyWhileAFullscreenAppHidesHim()
    {
        MeterScene scene = new(energy: 50);
        scene.PlayFullscreen();

        scene.Run(TenMinutes);

        Assert.Equal(50, scene.Meters.Energy);
        Assert.True(scene.Meters.Mood < 100);
    }

    [Fact]
    public void NeverGoesBelowZero()
    {
        MeterScene scene = new(energy: 1, mood: 1);

        scene.Run(TenMinutes);

        Assert.Equal(0, scene.Meters.Energy);
        Assert.Equal(0, scene.Meters.Mood);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LosesHalfHisMoodInFourHoursAwakeOrAsleep(bool asleep)
    {
        MeterScene scene = new();
        if (asleep)
        {
            scene.Pet.Handle(PetEvent.RestStarted);
            scene.Pet.Handle(PetEvent.FellAsleep);
        }

        scene.Run(TimeSpan.FromHours(4));

        Assert.Equal(50, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void SleepsWhileTheAppIsClosedAndStillMissesYou()
    {
        MeterScene scene = new(energy: 10);

        scene.CloseFor(TimeSpan.FromMinutes(6));
        Assert.Equal(70, scene.Meters.Energy, Decimals);

        scene.CloseFor(TimeSpan.FromHours(4) - TimeSpan.FromMinutes(6));
        Assert.Equal(100, scene.Meters.Energy);
        Assert.Equal(50, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void CountsAPcThatSleptLikeAClosedApp()
    {
        MeterScene scene = new(energy: 10);

        scene.Time.Advance(TimeSpan.FromMinutes(6));
        scene.Meters.Step();

        Assert.Equal(70, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void GoesDownHalfAsFastAgainWhenHungry()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(6));

        scene.Run(TimeSpan.FromHours(1));

        Assert.Equal(100 - (60 * 0.3 * 1.5), scene.Meters.Energy, Decimals);
        Assert.Equal(100 - (12.5 * 1.5), scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void SleepsNoFasterWhenHungry()
    {
        MeterScene scene = new(energy: 10, sinceLastMeal: TimeSpan.FromHours(6));

        scene.CloseFor(TimeSpan.FromMinutes(6));

        Assert.Equal(70, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void CountsOnlyTheTimeAfterHeGotHungryWhileTheAppWasClosed()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(5));

        scene.CloseFor(TimeSpan.FromHours(3));

        Assert.Equal(100 - (12.5 * (1 + (2 * 1.5))), scene.Meters.Mood, Decimals);
    }

    [Theory]
    [InlineData(Care.Petting, 95)]
    [InlineData(Care.Meal, 100)]
    [InlineData(Care.Catch, 90)]
    [InlineData(Care.Bone, 95)]
    public void DoingThingsWithHimUsesALittleFood(Care care, int foodAfterTen)
    {
        MeterScene scene = new();

        for (int i = 0; i < 10; i++)
        {
            scene.Meters.Enjoy(care);
        }

        Assert.Equal(foodAfterTen, scene.Stats.Food);
    }

    [Theory]
    [InlineData(Care.Petting, 50, 45)]
    [InlineData(Care.Meal, 60, 50)]
    [InlineData(Care.Catch, 45, 30)]
    [InlineData(Care.Bone, 50, 23)]
    public void EachCareChangesEnergyAndMood(Care care, double energy, double mood)
    {
        MeterScene scene = new(energy: 50, mood: 20);

        scene.Meters.Enjoy(care);

        Assert.Equal(energy, scene.Meters.Energy);
        Assert.Equal(mood, scene.Meters.Mood);
        Assert.Equal(0.5, scene.Meters.Bond);
        Assert.Equal(care, scene.Meters.LastCare);
        Assert.Equal(scene.Time.GetUtcNow(), scene.Meters.LastCareAt);
    }

    [Fact]
    public void NeverGoesAboveAHundred()
    {
        MeterScene scene = new(bond: 99.8);

        scene.Meters.Enjoy(Care.Meal);

        Assert.Equal(100, scene.Meters.Energy);
        Assert.Equal(100, scene.Meters.Mood);
        Assert.Equal(100, scene.Meters.Bond);
    }

    [Fact]
    public void ABoneTripCostsHalfAPoint()
    {
        MeterScene scene = new();

        scene.Meters.SetOutForABone();

        Assert.Equal(99.5, scene.Meters.Energy);
        Assert.Equal(0, scene.Meters.Bond);
    }

    [Fact]
    public void BondGrowsAtMostSevenAndAHalfADay()
    {
        MeterScene scene = new();

        CareTimes(scene, 20);
        Assert.Equal(7.5, scene.Meters.Bond);

        scene.CloseFor(TimeSpan.FromHours(1));
        CareTimes(scene, 1);
        Assert.Equal(7.5, scene.Meters.Bond);

        scene.CloseFor(TimeSpan.FromDays(1));
        CareTimes(scene, 20);
        Assert.Equal(15, scene.Meters.Bond);
    }

    [Theory]
    [InlineData(1, 40)]
    [InlineData(2, 40)]
    [InlineData(3, 38)]
    [InlineData(4, 36)]
    [InlineData(60, 0)]
    public void BondDropsFromTheSecondDayWithoutCare(int daysLater, double bond)
    {
        MeterScene scene = new(bond: 40);

        scene.CloseFor(TimeSpan.FromDays(daysLater));

        Assert.Equal(bond, scene.Meters.Bond);
    }

    [Fact]
    public void ADayWithCareGivesAFreeDayAgain()
    {
        MeterScene scene = new(bond: 40);
        scene.CloseFor(TimeSpan.FromDays(3));
        scene.Meters.Enjoy(Care.Petting);
        Assert.Equal(38.5, scene.Meters.Bond);

        scene.CloseFor(TimeSpan.FromDays(2));

        Assert.Equal(38.5, scene.Meters.Bond);
    }

    [Fact]
    public void LosesNothingIfTheClockGoesBack()
    {
        MeterScene scene = new(energy: 60, mood: 60, bond: 40);
        scene.Store.Save(scene.Store.Saved with { Meters = scene.Store.Saved.Meters! with { At = scene.Time.GetUtcNow() + TimeSpan.FromDays(9) } });

        scene.Open();

        Assert.Equal(60, scene.Meters.Energy);
        Assert.Equal(60, scene.Meters.Mood);
        Assert.Equal(40, scene.Meters.Bond);
    }

    [Fact]
    public void SavesOnceAMinuteAndKeepsWhatElseHeRemembers()
    {
        MeterScene scene = new();
        scene.Meters.Step();
        scene.Store.Save(scene.Store.Saved with { Bones = 9, Wears = [new ClothesItem(ClothesPiece.Collar)] });
        int saves = scene.Store.Saves;

        scene.Run(TimeSpan.FromMinutes(5));

        Assert.Equal(saves + 5, scene.Store.Saves);
        Assert.Equal(9, scene.Store.Saved.Bones);
        Assert.Equal([new ClothesItem(ClothesPiece.Collar)], scene.Store.Saved.Wears);
    }

    private static void CareTimes(MeterScene scene, int times)
    {
        for (int i = 0; i < times; i++)
        {
            scene.Meters.Enjoy(Care.Petting);
        }
    }

    [Fact]
    public void IsTiredBelowTwentyAndCrashedFromZeroUntilFull()
    {
        MeterScene scene = new(energy: 20);
        Assert.False(scene.Meters.IsTired);

        scene.Run(TimeSpan.FromMinutes(1));
        Assert.True(scene.Meters.IsTired);
        Assert.False(scene.Meters.IsCrashed);

        scene.Meters.SetForDebugging(energy: 0.2, mood: 100);
        scene.Run(TimeSpan.FromMinutes(1));
        Assert.True(scene.Meters.IsCrashed);

        scene.Meters.Enjoy(Care.Meal);
        Assert.True(scene.Meters.IsCrashed);
        scene.Pet.Handle(PetEvent.RestStarted);
        scene.Pet.Handle(PetEvent.FellAsleep);
        scene.Run(TimeSpan.FromMinutes(8.9));
        Assert.True(scene.Meters.IsCrashed);

        scene.Run(TimeSpan.FromMinutes(0.2));
        Assert.False(scene.Meters.IsCrashed);
    }

    [Theory]
    [InlineData(4, true, 40)]
    [InlineData(10, false, 100)]
    public void ClosingTheAppDoesNotCancelTheCrash(int minutes, bool stillCrashed, double energy)
    {
        MeterScene scene = new(energy: 0);

        scene.CloseFor(TimeSpan.FromMinutes(minutes));

        Assert.Equal(stillCrashed, scene.Meters.IsCrashed);
        Assert.Equal(energy, scene.Meters.Energy, Decimals);
    }
}
