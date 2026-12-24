using Core.Animation;
using Core.Pet;

namespace Tests.Rest;

public class TirednessTests
{
    private static readonly TimeSpan OneCycle = TimeSpan.FromSeconds(5);

    private static RestScene Crashed()
    {
        RestScene scene = new();
        scene.Meters.SetForDebugging(energy: 0, mood: 100);
        return scene;
    }

    private static RestScene AsleepFromTheCrash()
    {
        RestScene scene = Crashed();
        scene.RunUntil(ClipNames.SleepLoopZzz, userIsActive: true);
        return scene;
    }

    [Fact]
    public void AtZeroEnergyHeLiesDownAndDozesOffAtOnce()
    {
        RestScene scene = Crashed();

        scene.RunUntil(ClipNames.SleepLoopZzz, userIsActive: true);

        Assert.Equal([ClipNames.LieDown, ClipNames.DozeOff, ClipNames.SleepLoopZzz], scene.RestClips);
    }

    [Fact]
    public void SleepsUntilHalfHisEnergyIsBackWhateverYouDo()
    {
        RestScene scene = AsleepFromTheCrash();

        TimeSpan slept = scene.RunUntil(ClipNames.WakeUp, userIsActive: true);

        Assert.InRange(slept, TimeSpan.FromMinutes(14.5), TimeSpan.FromMinutes(15) + OneCycle);
        Assert.InRange(scene.Meters.Energy, 50, 51);
        scene.RunUntil(PetState.Idle, userIsActive: true);
    }

    [Fact]
    public void AClickOpensTheMenuButDoesNotWakeHim()
    {
        RestScene scene = AsleepFromTheCrash();

        scene.Menu.Open();
        scene.Resting.Request();
        scene.Run(TimeSpan.FromMinutes(1), userIsActive: true);

        Assert.True(scene.Menu.IsOpen);
        Assert.Equal(PetState.Sleeping, scene.Pet.State);
        Assert.DoesNotContain(ClipNames.WakeUp, scene.RestClips);
    }

    [Fact]
    public void LooksBackFirstIfHeCrashesWhileTheMenuIsOpen()
    {
        RestScene scene = new();
        scene.Menu.Open();
        scene.RunUntil(ClipNames.LookLoop, userIsActive: true);

        scene.Meters.SetForDebugging(energy: 0, mood: 100);
        scene.RunUntil(PetState.Sleeping, userIsActive: true);

        Assert.Equal([ClipNames.LookBack, ClipNames.LieDown, ClipNames.DozeOff], scene.RestClips.TakeLast(3));
    }

    [Fact]
    public void FinishesHisWalkBeforeHeCrashes()
    {
        RestScene scene = Crashed();
        scene.Pet.Handle(PetEvent.WanderDue);

        scene.Run(OneCycle, userIsActive: true);
        Assert.Equal(PetState.Walk, scene.Pet.State);

        scene.Pet.Handle(PetEvent.Arrived);
        scene.RunUntil(PetState.Sleeping, userIsActive: true);
    }

    [Fact]
    public void LiesDownAndSleepsOnAfterADrag()
    {
        RestScene scene = AsleepFromTheCrash();
        scene.Pet.Handle(PetEvent.DragStarted);
        scene.Player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);
        scene.Run(OneCycle, userIsActive: true);
        Assert.Equal(PetState.Dragged, scene.Pet.State);
        int before = scene.RestClips.Count();

        scene.Pet.Handle(PetEvent.Dropped);
        scene.Pet.Handle(PetEvent.Landed);
        scene.Player.Play(ClipNames.Land, ClipNames.IdleLoop);
        scene.RunUntil(ClipNames.SleepLoopZzz, userIsActive: true);

        Assert.Equal([ClipNames.Land, ClipNames.LieDown, ClipNames.DozeOff, ClipNames.SleepLoopZzz], scene.RestClips.Skip(before));
    }

    [Fact]
    public void DozesOffStraightAwayIfHeIsAlreadyLyingDown()
    {
        RestScene scene = new();
        scene.Resting.Request();
        scene.RunUntil(ClipNames.RestLoop, userIsActive: true);

        scene.Meters.SetForDebugging(energy: 0, mood: 100);
        TimeSpan took = scene.RunUntil(PetState.Sleeping, userIsActive: true);

        Assert.InRange(took, TimeSpan.Zero, OneCycle);
        Assert.InRange(scene.RunUntil(ClipNames.WakeUp, userIsActive: true), TimeSpan.FromMinutes(14.5), TimeSpan.FromMinutes(15) + OneCycle);
    }

    [Fact]
    public void SleepsOnUntilYouAreBackIfYouLeft()
    {
        RestScene scene = Crashed();

        scene.Run(TimeSpan.FromMinutes(30));
        Assert.Equal(PetState.Sleeping, scene.Pet.State);

        scene.Idle.Input();
        scene.RunUntil(ClipNames.WakeUp);
    }

    [Fact]
    public void ATiredBreakIsHalfAMinuteToAMinuteOfLyingAwake()
    {
        RestScene scene = new();
        scene.Meters.SetForDebugging(energy: 15, mood: 100);

        scene.Resting.LieDownForAWhile();
        scene.RunUntil(ClipNames.RestLoop, userIsActive: true);
        TimeSpan lay = scene.RunUntil(ClipNames.GetUp, userIsActive: true);
        scene.RunUntil(PetState.Idle, userIsActive: true);

        Assert.InRange(lay, scene.Settings.TiredLiesForMin, scene.Settings.TiredLiesForMax + OneCycle);
        Assert.Equal([ClipNames.LieDown, ClipNames.RestLoop, ClipNames.GetUp], scene.RestClips.Distinct());
    }

    [Fact]
    public void AClickEndsATiredBreak()
    {
        RestScene scene = new();
        scene.Meters.SetForDebugging(energy: 15, mood: 100);
        scene.Resting.LieDownForAWhile();
        scene.RunUntil(ClipNames.RestLoop, userIsActive: true);

        scene.Menu.Open();

        Assert.InRange(scene.RunUntil(PetState.Idle, userIsActive: true), TimeSpan.Zero, OneCycle);
    }
}
