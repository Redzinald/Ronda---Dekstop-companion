using Core.Animation;
using Core.Pet;

namespace Tests.Rest;

public class RestingTests
{
    private static readonly TimeSpan OneCycle = TimeSpan.FromSeconds(5);

    [Fact]
    public void TheRestButtonNapsForFiveMinutesWhenHeIsNotTiredThenHeWakesUp()
    {
        RestScene scene = new();

        scene.Resting.Request();
        scene.RunUntil(ClipNames.LieDown, userIsActive: true);
        TimeSpan lay = scene.RunUntil(PetState.Sleeping, userIsActive: true);
        TimeSpan slept = scene.RunUntil(ClipNames.WakeUp, userIsActive: true);
        scene.RunUntil(PetState.Idle, userIsActive: true);

        Assert.InRange(slept, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5) + OneCycle);
        Assert.Equal([ClipNames.LieDown, ClipNames.RestLoop, ClipNames.DozeOff, ClipNames.SleepLoopZzz, ClipNames.WakeUp], scene.RestClips.Distinct());
        Assert.InRange(lay, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1) + OneCycle);
    }

    [Fact]
    public void TheRestButtonNapsUntilHisEnergyIsFullAndCheersHimUp()
    {
        RestScene scene = new();
        scene.Meters.SetForDebugging(energy: 40, mood: 50);

        scene.Resting.Request();
        scene.RunUntil(PetState.Sleeping, userIsActive: true);
        double mood = scene.Meters.Mood;
        TimeSpan slept = scene.RunUntil(ClipNames.WakeUp, userIsActive: true);

        Assert.InRange(slept, TimeSpan.FromMinutes(18), TimeSpan.FromMinutes(18.5));
        Assert.Equal(mood + 10, scene.Meters.Mood, 1);
    }

    [Fact]
    public void LiesDownAfterThreeMinutesWithoutInputAndSleepsAMinuteLater()
    {
        RestScene scene = new();

        TimeSpan bored = scene.RunUntil(ClipNames.LieDown);
        TimeSpan lay = scene.RunUntil(PetState.Sleeping);

        Assert.InRange(bored, TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(3) + OneCycle);
        Assert.InRange(lay, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1) + OneCycle);
    }

    [Fact]
    public void StaysUpWhileTheUserIsActive()
    {
        RestScene scene = new();

        scene.Run(TimeSpan.FromMinutes(20), userIsActive: true);

        Assert.Empty(scene.RestClips);
    }

    [Fact]
    public void SleepsUntilThereIsInputWhenHeFellAsleepByHimself()
    {
        RestScene scene = new();

        scene.RunUntil(PetState.Sleeping);
        scene.Run(TimeSpan.FromMinutes(45));
        Assert.Equal(PetState.Sleeping, scene.Pet.State);

        scene.Idle.Input();
        scene.RunUntil(PetState.Idle);
        Assert.Equal([ClipNames.WakeUp, ClipNames.HappyBarkOnce], scene.RestClips.TakeLast(2));
    }

    [Fact]
    public void GetsUpOnInputWhileLyingAwake()
    {
        RestScene scene = new();

        scene.RunUntil(ClipNames.RestLoop);
        scene.Idle.Input();
        scene.RunUntil(PetState.Idle);

        Assert.Equal([ClipNames.LieDown, ClipNames.RestLoop, ClipNames.GetUp], scene.RestClips);
    }

    [Fact]
    public void FinishesLyingDownBeforeGettingUp()
    {
        RestScene scene = new();

        scene.RunUntil(ClipNames.LieDown);
        scene.Idle.Input();
        scene.RunUntil(PetState.Idle);

        Assert.Equal([ClipNames.LieDown, ClipNames.GetUp], scene.RestClips);
    }

    [Fact]
    public void KeepsSleepingAfterTheNapWhileTheUserIsAway()
    {
        RestScene scene = new();

        scene.Resting.Request();
        scene.Run(TimeSpan.FromMinutes(30));
        Assert.Equal(PetState.Sleeping, scene.Pet.State);

        scene.Idle.Input();
        scene.RunUntil(ClipNames.WakeUp);
    }

    [Fact]
    public void AClickWakesHimFromANapAndHeLooksAtYou()
    {
        RestScene scene = new();
        scene.Resting.Request();
        scene.RunUntil(ClipNames.SleepLoopZzz, userIsActive: true);

        scene.Menu.Open();
        scene.RunUntil(ClipNames.LookLoop, userIsActive: true);

        Assert.Equal([ClipNames.WakeUp, ClipNames.LookTurn, ClipNames.LookLoop], scene.RestClips.TakeLast(3));
    }

    [Fact]
    public void AClickBeforeHeLiesDownCallsItOff()
    {
        RestScene scene = new();
        scene.Resting.Request();
        scene.Resting.Step();
        Assert.Equal(PetState.Resting, scene.Pet.State);

        scene.Menu.Open();
        scene.Run(OneCycle, userIsActive: true);

        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.DoesNotContain(ClipNames.LieDown, scene.RestClips);
    }

    [Fact]
    public void LooksBackFirstWhenRestIsPressedInTheMenu()
    {
        RestScene scene = new();
        scene.Menu.Open();
        scene.RunUntil(ClipNames.LookLoop, userIsActive: true);

        scene.Resting.Request();
        scene.Menu.Close();
        scene.RunUntil(ClipNames.LieDown, userIsActive: true);

        Assert.Equal([ClipNames.LookBack, ClipNames.LieDown], scene.RestClips.TakeLast(2));
    }

    [Fact]
    public void DoesNotLieDownByHimselfWhileTheMenuIsOpen()
    {
        RestScene scene = new();
        scene.Menu.Open();

        scene.Run(TimeSpan.FromMinutes(10));

        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void WaitsForTheWalkToEnd()
    {
        RestScene scene = new();
        scene.Pet.Handle(PetEvent.WanderDue);
        scene.Resting.Request();
        scene.Run(OneCycle, userIsActive: true);
        Assert.Equal(PetState.Walk, scene.Pet.State);

        scene.Pet.Handle(PetEvent.Arrived);
        scene.RunUntil(ClipNames.LieDown, userIsActive: true);
    }

    [Fact]
    public void AGrabEndsTheNap()
    {
        RestScene scene = new();
        scene.Resting.Request();
        scene.RunUntil(PetState.Sleeping, userIsActive: true);

        scene.Pet.Handle(PetEvent.DragStarted);
        scene.Player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);
        scene.Resting.Request();
        scene.Run(OneCycle, userIsActive: true);
        scene.Pet.Handle(PetEvent.Dropped);
        scene.Pet.Handle(PetEvent.Landed);
        scene.Player.Play(ClipNames.Land, ClipNames.IdleLoop);
        scene.Run(OneCycle, userIsActive: true);

        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.Equal(ClipNames.IdleLoop, scene.Player.CurrentClip);
    }

    [Theory]
    [InlineData(true, ClipNames.SleepLoopZzz, ClipNames.SleepDreamZzz)]
    [InlineData(false, ClipNames.SleepLoop, ClipNames.SleepDream)]
    public void DreamsInPlaceOfALoopAndNeverMixesTheZs(bool zzz, string loop, string dream)
    {
        RestScene scene = new(dreamChance: 1, zzz);

        scene.RunUntil(PetState.Sleeping);
        scene.Run(TimeSpan.FromSeconds(20));

        Assert.Equal([ClipNames.DozeOff, loop, dream, loop, dream], scene.RestClips.SkipWhile(clip => clip != ClipNames.DozeOff).Take(5));
        Assert.Equal([ClipNames.LieDown, ClipNames.RestLoop, ClipNames.DozeOff, loop, dream], scene.RestClips.Distinct());
    }

    [Fact]
    public void DreamsAboutFifteenPercentOfTheTime()
    {
        RestScene scene = new(dreamChance: new Core.Settings.RondaSettings().DreamChance);

        scene.RunUntil(PetState.Sleeping);
        scene.Run(TimeSpan.FromHours(2));

        double loops = scene.RestClips.Count(clip => clip == ClipNames.SleepLoopZzz);
        double dreams = scene.RestClips.Count(clip => clip == ClipNames.SleepDreamZzz);
        Assert.InRange(dreams / loops, 0.11, 0.19);
    }

    [Theory]
    [InlineData(14.5, false)]
    [InlineData(15, true)]
    public void BarksToWelcomeYouAfterSleepingLongWhileYouWereAway(double minutes, bool barks)
    {
        RestScene scene = new();
        scene.RunUntil(PetState.Sleeping);
        scene.Run(TimeSpan.FromMinutes(minutes));

        scene.RunUntil(PetState.Idle, userIsActive: true);
        scene.Run(TimeSpan.FromSeconds(5), userIsActive: true);

        Assert.Equal(barks ? 1 : 0, scene.RestClips.Count(clip => clip == ClipNames.HappyBarkOnce));
        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void DoesNotBarkAfterALongNap()
    {
        RestScene scene = new();
        scene.Meters.SetForDebugging(energy: 25, mood: 50);
        scene.Resting.Request();
        scene.RunUntil(PetState.Sleeping, userIsActive: true);

        Assert.True(scene.RunUntil(PetState.Idle, userIsActive: true) > TimeSpan.FromMinutes(15));
        scene.Run(TimeSpan.FromSeconds(5), userIsActive: true);

        Assert.DoesNotContain(ClipNames.HappyBarkOnce, scene.RestClips);
    }
}
