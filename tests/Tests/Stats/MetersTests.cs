using Core.Clothes;
using Core.Pet;
using Core.Stats;
using Core.Tricks;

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

        Assert.Equal(98, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void TuggingTiresHimMoreThanACatch()
    {
        MeterScene ball = new();
        ball.Meters.Enjoy(Care.Catch);
        MeterScene rope = new();
        rope.Pet.Handle(PetEvent.RopeFound);
        rope.Pet.Handle(PetEvent.TugStarted);

        rope.Run(TimeSpan.FromSeconds(8));

        Assert.InRange(rope.Meters.Energy, 95.9, 96.1);
        Assert.True(100 - rope.Meters.Energy > 100 - ball.Meters.Energy);
    }

    [Fact]
    public void TwentySecondsWithTheDuckUseTwoEnergy()
    {
        MeterScene still = new();
        MeterScene duck = new();
        duck.Pet.Handle(PetEvent.DuckPlayStarted);

        still.Run(TimeSpan.FromSeconds(20));
        duck.Run(TimeSpan.FromSeconds(20));

        Assert.Equal(2, still.Meters.Energy - duck.Meters.Energy, Decimals);
    }

    [Fact]
    public void StopsGettingTiredThreeMinutesAfterYourLastInput()
    {
        MeterScene scene = new();

        scene.Run(TenMinutes, userIsActive: false);

        Assert.InRange(scene.Meters.Energy, 100 - (3 * 0.2) - 0.01, 100 - (3 * 0.2) + 0.01);
    }

    [Fact]
    public void WalkingCostsExtra()
    {
        MeterScene scene = new();
        scene.Pet.Handle(PetEvent.WanderDue);

        scene.Run(TenMinutes);

        Assert.Equal(96, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void RestsWhileHeSleepsButNotWhileHeOnlyLiesDown()
    {
        MeterScene scene = new(energy: 50);
        scene.Pet.Handle(PetEvent.RestStarted);
        scene.Run(TimeSpan.FromMinutes(1));
        Assert.Equal(49.8, scene.Meters.Energy, Decimals);

        scene.Pet.Handle(PetEvent.FellAsleep);
        scene.Run(TimeSpan.FromMinutes(3));
        Assert.Equal(59.8, scene.Meters.Energy, Decimals);

        scene.Run(TimeSpan.FromMinutes(13));
        Assert.Equal(100, scene.Meters.Energy);
    }

    [Fact]
    public void RestsSlowlyWhileAFullscreenAppHidesHim()
    {
        MeterScene scene = new(energy: 50);
        scene.PlayFullscreen();

        scene.Run(TenMinutes);

        Assert.Equal(55, scene.Meters.Energy, Decimals);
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
    [InlineData(false, 50)]
    [InlineData(true, 100)]
    public void LosesHalfHisMoodInTwoAndThreeQuarterHoursButNotAsleep(bool asleep, double mood)
    {
        MeterScene scene = new();
        if (asleep)
        {
            scene.Pet.Handle(PetEvent.RestStarted);
            scene.Pet.Handle(PetEvent.FellAsleep);
        }

        scene.Run(TimeSpan.FromHours(2.75));

        Assert.Equal(mood, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void SleepsWhileTheAppIsClosedAndStillMissesYou()
    {
        MeterScene scene = new(energy: 10);

        scene.CloseFor(TimeSpan.FromMinutes(6));
        Assert.Equal(30, scene.Meters.Energy, Decimals);

        scene.CloseFor(TimeSpan.FromHours(2.75) - TimeSpan.FromMinutes(6));
        Assert.Equal(100, scene.Meters.Energy);
        Assert.Equal(50, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void CountsAPcThatSleptLikeAClosedApp()
    {
        MeterScene scene = new(energy: 10);

        scene.Time.Advance(TimeSpan.FromMinutes(6));
        scene.Meters.Step();

        Assert.Equal(30, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void GoesDownHalfAsFastAgainWhenHungry()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(8));

        scene.Run(TimeSpan.FromHours(1));

        Assert.Equal(100 - (60 * 0.2 * 1.5), scene.Meters.Energy, Decimals);
        Assert.Equal(100 - (100 / 5.5 * 1.5), scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void SleepsNoFasterWhenHungry()
    {
        MeterScene scene = new(energy: 10, sinceLastMeal: TimeSpan.FromHours(8));

        scene.CloseFor(TimeSpan.FromMinutes(6));

        Assert.Equal(30, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void CountsOnlyTheTimeAfterHeGotHungryWhileTheAppWasClosed()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(7));

        scene.CloseFor(TimeSpan.FromHours(3));

        Assert.Equal(100 - (100 / 5.5 * (1 + (2 * 1.5))), scene.Meters.Mood, Decimals);
    }

    [Theory]
    [InlineData(Care.Petting, 100)]
    [InlineData(Care.Meal, 100)]
    [InlineData(Care.Catch, 90)]
    [InlineData(Care.Bone, 100)]
    [InlineData(Care.Trick, 90)]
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
    [InlineData(Care.Catch, 48, 30)]
    [InlineData(Care.Bone, 50, 23)]
    public void EachCareChangesEnergyAndMood(Care care, double energy, double mood)
    {
        MeterScene scene = new(energy: 50, mood: 20);

        scene.Meters.Enjoy(care);

        Assert.Equal(energy, scene.Meters.Energy);
        Assert.Equal(mood, scene.Meters.Mood);
        Assert.Equal(0.9, scene.Meters.Bond);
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
    public void OnlyTheFirstOfEachKindADayGrowsTheBondUpToThreeAndAHalf()
    {
        MeterScene scene = new(mood: 0);

        foreach (double bond in (double[])[0.9, 0.9])
        {
            scene.Meters.Enjoy(Care.Bone);
            Assert.Equal(bond, scene.Meters.Bond, Decimals);
        }

        EnjoyEverything(scene);
        Assert.Equal(3.5, scene.Meters.Bond, Decimals);

        scene.CloseFor(TimeSpan.FromHours(1));
        EnjoyEverything(scene);
        Assert.Equal(3.5, scene.Meters.Bond, Decimals);

        scene.CloseFor(TimeSpan.FromDays(1));
        EnjoyEverything(scene);
        Assert.Equal(7, scene.Meters.Bond, Decimals);
    }

    [Theory]
    [InlineData(70, 0.9)]
    [InlineData(71, 1.35)]
    public void AHappyDogBondsFaster(double mood, double bond)
    {
        MeterScene scene = new(mood: mood);

        scene.Meters.Enjoy(Care.Bone);

        Assert.Equal(mood > 70, scene.Meters.Mood > 73);
        Assert.Equal(bond, scene.Meters.Bond, Decimals);
    }

    [Theory]
    [InlineData(1, 40)]
    [InlineData(2, 38)]
    [InlineData(3, 36)]
    [InlineData(30, 0)]
    public void BondDropsFromTheSecondDayYouUsedThePcAndIgnoredHim(int daysIgnored, double bond)
    {
        MeterScene scene = new(bond: 40);
        scene.Meters.Enjoy(Care.Bone);
        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: 40);
        UseThePcOnDays(scene, daysIgnored + 1);

        Assert.Equal(bond, scene.Meters.Bond, Decimals);
    }

    [Fact]
    public void AHolidayCostsNoBond()
    {
        MeterScene scene = new(bond: 40);
        scene.Run(TimeSpan.FromSeconds(5));

        scene.CloseFor(TimeSpan.FromDays(14));
        scene.Run(TimeSpan.FromSeconds(5));

        Assert.Equal(40, scene.Meters.Bond);
    }

    [Fact]
    public void ADayWithCareGivesAFreeDayAgain()
    {
        MeterScene scene = new(bond: 40);
        UseThePcOnDays(scene, 3);
        Assert.Equal(38, scene.Meters.Bond);
        scene.Meters.SetForDebugging(energy: 100, mood: 50);
        scene.Meters.Enjoy(Care.Petting);
        Assert.Equal(38.9, scene.Meters.Bond, Decimals);

        UseThePcOnDays(scene, 2);

        Assert.Equal(38.9, scene.Meters.Bond, Decimals);
    }

    [Theory]
    [InlineData(Care.Petting, 25, 12.5, 6.25)]
    [InlineData(Care.Catch, 10, 8, 6.4)]
    [InlineData(Care.Bone, 3, 3, 3)]
    public void TheSameThingAgainCheersHimUpLess(Care care, double first, double second, double third)
    {
        MeterScene scene = new(mood: 0);
        double mood = 0;
        foreach (double more in (double[])[first, second, third])
        {
            scene.Meters.Enjoy(care);
            mood += more;
            Assert.Equal(mood, scene.Meters.Mood, Decimals);
        }

        scene.Time.Advance(TimeSpan.FromMinutes(30));
        scene.Meters.SetForDebugging(energy: 100, mood: 0);
        scene.Meters.Enjoy(care);
        Assert.Equal(first, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void EachTrickWeakensAndTiresOnItsOwn()
    {
        MeterScene scene = new(mood: 0);

        scene.Meters.Enjoy(Care.Trick, Trick.GivePaw);
        scene.Meters.Enjoy(Care.Trick, Trick.Spin);
        Assert.Equal(16, scene.Meters.Mood, Decimals);
        Assert.Equal(97, scene.Meters.Energy, Decimals);

        scene.Open();
        scene.Meters.Enjoy(Care.Trick, Trick.Spin);
        Assert.Equal(20, scene.Meters.Mood, Decimals);

        scene.Meters.Enjoy(Care.Trick, Trick.RollOver);
        Assert.Equal(90, scene.Meters.Energy, Decimals);
    }

    [Fact]
    public void ATreatFillsUpTheTricksMoodAndWeakensWithTheTrick()
    {
        MeterScene scene = new(mood: 0);
        double mood = 0;
        foreach ((double trick, double treat) in ((double, double)[])[(8, 12), (4, 6), (2, 3)])
        {
            scene.Meters.Enjoy(Care.Trick, Trick.Spin);
            mood += trick;
            Assert.Equal(mood, scene.Meters.Mood, Decimals);

            scene.Meters.EnjoySnack(Trick.Spin);
            mood += treat;
            Assert.Equal(mood, scene.Meters.Mood, Decimals);
        }

        scene.Meters.EnjoySnack();
        Assert.Equal(mood + 5, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void ASnackCheersHimUpHalfAsMuchEachTimeAndGivesNoBondOrEnergy()
    {
        MeterScene scene = new(energy: 50, mood: 0, sinceLastMeal: TimeSpan.FromHours(4));

        scene.Meters.EnjoySnack();
        Assert.Equal(5, scene.Meters.Mood, Decimals);
        scene.Open();
        scene.Meters.EnjoySnack();
        Assert.Equal(7.5, scene.Meters.Mood, Decimals);

        Assert.Equal(70, scene.Stats.Food);
        Assert.Equal(50, scene.Meters.Energy, Decimals);
        Assert.Equal(0, scene.Meters.Bond);
        Assert.Null(scene.Meters.LastCare);

        scene.Time.Advance(scene.Settings.RepeatsWithin);
        scene.Meters.SetForDebugging(energy: 50, mood: 0);
        scene.Meters.EnjoySnack();
        Assert.Equal(5, scene.Meters.Mood, Decimals);
    }

    [Theory]
    [InlineData(8, 59, 30)]
    [InlineData(8, 61, 15)]
    [InlineData(6, 179, 30)]
    [InlineData(6, 181, 15)]
    public void AMealIsLateAnHourAfterHeGotHungry(int hoursSinceTheMeal, int minutesAtThePc, double mood)
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(hoursSinceTheMeal));
        scene.Run(TimeSpan.FromMinutes(minutesAtThePc));
        scene.Meters.SetForDebugging(energy: 50, mood: 0);

        scene.Meters.Enjoy(Care.Meal);

        Assert.Equal(mood, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void AMealAfterASnackIsNotLate()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(8));
        scene.Run(TimeSpan.FromMinutes(61));
        scene.Meters.EnjoySnack();
        scene.Meters.SetForDebugging(energy: 50, mood: 0);

        scene.Meters.Enjoy(Care.Meal);

        Assert.Equal(30, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void AWaitSavedWhileHeIsNotHungryDoesNotMakeTheMealLate()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(7));
        scene.Store.Save(scene.Store.Saved with { Meters = scene.Store.Saved.Meters! with { MealWaitedFor = TimeSpan.FromHours(2) } });
        scene.Open();
        scene.Meters.SetForDebugging(energy: 50, mood: 0);

        scene.Meters.Enjoy(Care.Meal);

        Assert.Equal(30, scene.Meters.Mood, Decimals);
    }

    [Fact]
    public void BreakfastIsNotLateBecauseThePcWasOffAtNight()
    {
        MeterScene scene = new();
        scene.CloseFor(TimeSpan.FromHours(12));
        scene.Run(TimeSpan.FromMinutes(10));
        scene.Meters.SetForDebugging(energy: 50, mood: 0);

        scene.Meters.Enjoy(Care.Meal);

        Assert.Equal(30, scene.Meters.Mood, Decimals);
    }

    [Theory]
    [InlineData(5.9, 0)]
    [InlineData(6.1, 40)]
    public void IsGladToSeeYouAfterSixHours(double hoursAway, double mood)
    {
        MeterScene closed = new(mood: 0);
        closed.Run(TimeSpan.FromSeconds(5));
        closed.CloseFor(TimeSpan.FromHours(hoursAway));
        closed.Idle.Input();
        closed.Meters.Step();
        Assert.Equal(mood, closed.Meters.Mood, 1);

        MeterScene idle = new(mood: 0);
        idle.Run(TimeSpan.FromSeconds(5));
        idle.Run(TimeSpan.FromHours(hoursAway), userIsActive: false);
        Assert.Equal(0, idle.Meters.Mood);
        idle.Idle.Input();
        idle.Meters.Step();
        Assert.Equal(mood, idle.Meters.Mood, 1);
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

    private static void EnjoyEverything(MeterScene scene)
    {
        foreach (Care care in Enum.GetValues<Care>())
        {
            scene.Meters.Enjoy(care);
        }
    }

    private static void UseThePcOnDays(MeterScene scene, int days)
    {
        for (int day = 0; day < days; day++)
        {
            scene.Run(TimeSpan.FromSeconds(5));
            scene.CloseFor(TimeSpan.FromDays(1));
        }

        scene.Idle.Input();
        scene.Meters.Step();
    }

    [Fact]
    public void IsTiredBelowTwentyAndCrashedFromZeroUntilFifty()
    {
        MeterScene scene = new(energy: 20);
        Assert.False(scene.Meters.IsTired);

        scene.Run(TimeSpan.FromMinutes(1));
        Assert.True(scene.Meters.IsTired);
        Assert.False(scene.Meters.IsCrashed);

        scene.Meters.SetForDebugging(energy: 0.1, mood: 100);
        scene.Run(TimeSpan.FromMinutes(1));
        Assert.True(scene.Meters.IsCrashed);

        scene.Meters.Enjoy(Care.Meal);
        Assert.True(scene.Meters.IsCrashed);
        scene.Pet.Handle(PetEvent.RestStarted);
        scene.Pet.Handle(PetEvent.FellAsleep);
        scene.Run(TimeSpan.FromMinutes(11.9));
        Assert.True(scene.Meters.IsCrashed);

        scene.Run(TimeSpan.FromMinutes(0.2));
        Assert.False(scene.Meters.IsCrashed);
    }

    [Theory]
    [InlineData(12, true, 40)]
    [InlineData(15, false, 50)]
    public void ClosingTheAppDoesNotCancelTheCrash(int minutes, bool stillCrashed, double energy)
    {
        MeterScene scene = new(energy: 0);

        scene.CloseFor(TimeSpan.FromMinutes(minutes));

        Assert.Equal(stillCrashed, scene.Meters.IsCrashed);
        Assert.Equal(energy, scene.Meters.Energy, Decimals);
    }
}
