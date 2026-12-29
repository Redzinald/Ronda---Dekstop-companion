using Core.Animation;
using Core.BoneCollect;
using Core.BoneFetch;
using Core.Clothes;
using Core.ClothesCollect;
using Core.Feeding;
using Core.Hiding;
using Core.Pet;
using Core.Petting;
using Core.Presents;
using Core.Settings;
using Core.Shop;
using Core.Snacks;
using Core.Stats;
using Core.Tricks;

using Tests.Attention;
using Tests.Hiding;
using Tests.Menu.Scene;
using Tests.Pet;
using Tests.Play;
using Tests.Rest;
using Tests.Snacks;

namespace Tests.Stats;

public class CareEffectsTests
{
    private readonly FetchScene _scene = new(ClipNames.CatchLow);
    private readonly FakeIdleMonitor _idle;
    private readonly Stroking _stroking;
    private readonly Core.Feeding.Feeding _feeding;
    private readonly BoneTrip _boneTrip;
    private readonly Performing _performing;
    private readonly PawShaking _pawShaking;
    private readonly FakeMouseCursor _cursor = new(400);
    private readonly Biscuit _biscuit;
    private readonly Snacking _snacking;
    private readonly SnackOffer _snackOffer;
    private readonly Meters _meters;
    private Coordinates _position = new(500, FetchScene.StandingTop);

    public CareEffectsTests()
    {
        RondaSettings settings = _scene.Settings;
        FakePetMemoryStore store = new(new PetMemory { Snacks = 5 });
        Hunger hunger = new(store, _scene.Time, settings);
        FullscreenHiding hiding = new(new FullscreenFinder(new FakeForegroundApp(), settings, _scene.Time), _scene.Pet, _scene.Menu);
        BoneCollecting collecting = new(new Bones(store), new BoneShow(new FakeSystemAnimations(), _scene.Time, settings), settings);
        Wardrobe wardrobe = new(store, settings);
        PresentSchedule presents = new(_scene.Meters, store, _scene.Time, settings, new Random(1));
        KnownTricks known = new(store);
        known.Learn(Trick.GivePaw);
        _performing = new Performing(_scene.Pet, _scene.Player, FetchScene.Clips, known);
        _pawShaking = new PawShaking(_scene.Pet, _scene.Player, FetchScene.Clips, _scene.Turning, _cursor, hiding, _scene.Time, settings);
        PresentOpening opening = new(presents, wardrobe, new ClothesShow(new FakeSystemAnimations(), _performing, _scene.Time, settings), collecting, settings, new Random(1));
        _idle = new FakeIdleMonitor(_scene.Time);
        _stroking = new Stroking(_scene.Pet, _scene.Player, FetchScene.Clips, _scene.Fetch, _scene.Ball, _scene.Time, settings, new Random(1));
        _feeding = new Core.Feeding.Feeding(_scene.Pet, _scene.Player, FetchScene.Clips, _scene.Turning, hunger, settings);
        _boneTrip = new BoneTrip(_scene.Pet, _scene.Player, FetchScene.Clips, _scene.Turning, _scene.BoneSpot, _scene.GrabAndDrop, _scene.Menu, hiding, _scene.Fetch, collecting, new BoneClock(store, _scene.Meters, _scene.Time, settings), presents, opening, _scene.Meters, _scene.Time, settings, new Random(1));
        _meters = new Meters(store, hunger, _scene.Pet, _idle, hiding, _scene.Time, settings);
        _biscuit = new Biscuit(_cursor, _scene.Time, settings);
        SnackStock stock = new(store);
        _snacking = new Snacking(_scene.Pet, _scene.Player, FetchScene.Clips, _scene.Turning, new SnackAim(FetchScene.Clips), _biscuit, stock, hiding, _scene.Time, settings);
        _snackOffer = new SnackOffer(_scene.Pet, _scene.Player, _performing, _snacking, stock, _biscuit, hiding, new FakeRightClicks(), _scene.Time, settings);
        _ = new CareEffects(_meters, _stroking, _feeding, _scene.Fetch, _boneTrip, _performing, _snacking);
        _scene.Time.Advance(settings.PcInUseWithin);
        _meters.SetForDebugging(energy: 50, mood: 20);
    }

    [Fact]
    public void APettingCountsOnceItIsFinished()
    {
        _stroking.Request();
        RunUntil(() => _scene.Player.CurrentClip is ClipNames.PetLoop or ClipNames.PatLoop or ClipNames.BellyLoop);
        Assert.Null(_meters.LastCare);

        RunUntil(() => _scene.Pet.State == PetState.Idle);

        Assert.Equal(Care.Petting, _meters.LastCare);
        Assert.Equal(0.9, _meters.Bond);
    }

    [Fact]
    public void APettingCutShortByAGrabDoesNotCount()
    {
        _stroking.Request();
        RunUntil(() => _scene.Pet.State == PetState.BeingPetted);

        _scene.Pet.Handle(PetEvent.DragStarted);
        Run(200);

        Assert.Null(_meters.LastCare);
    }

    [Fact]
    public void ATrickCheersHimUpAndTiresHimOnceItIsFinished()
    {
        _meters.SetForDebugging(energy: 80, mood: 40);
        _performing.Request(Trick.GivePaw);
        RunUntil(() => _scene.Player.CurrentClip == ClipNames.PawUp);
        Assert.Null(_meters.LastCare);

        RunUntil(() => _scene.Pet.State == PetState.Idle);

        Assert.Equal(Care.Trick, _meters.LastCare);
        Assert.Equal(79, _meters.Energy, 6);
        Assert.InRange(_meters.Mood, 47, 48);
    }

    [Fact]
    public void TheTreatAfterATrickCountsOnceHeHasIt()
    {
        _meters.SetForDebugging(energy: 80, mood: 40);
        _performing.Request(Trick.GivePaw);
        RunUntil(() => _snackOffer.IsOpen);
        _snackOffer.Accept();
        RunUntil(() => _biscuit.IsOut);
        Assert.InRange(_meters.Mood, 47, 48);

        _cursor.X = _position.X + 30;
        _cursor.Y = _position.Y + 101;
        RunUntil(() => _scene.Player.CurrentClip == ClipNames.SnackCrunch);

        Assert.InRange(_meters.Mood, 59, 60);
    }

    [Fact]
    public void AFailedLessonTiresHimOnceItIsOver()
    {
        _meters.SetForDebugging(energy: 80, mood: 40);
        _performing.Try(new Lesson(Trick.Spin, IsLearned: false));
        RunUntil(() => _scene.Player.CurrentClip == ClipNames.FailSpin);
        Assert.Equal(80, _meters.Energy, 6);

        _scene.Player.Play(ClipNames.SignSadOver, ClipNames.IdleLoop);
        RunUntil(() => _scene.Pet.State == PetState.Idle);

        Assert.Equal(78, _meters.Energy, 6);
        Assert.Null(_meters.LastCare);
        Assert.False(_snackOffer.IsOpen);
    }

    [Fact]
    public void ATrickCutShortByAGrabDoesNotCount()
    {
        _performing.Request(Trick.GivePaw);
        RunUntil(() => _scene.Player.CurrentClip == ClipNames.PawUp);

        _scene.Pet.Handle(PetEvent.DragStarted);
        Run(200);

        Assert.Null(_meters.LastCare);
        Assert.Equal(50, _meters.Energy, 6);
    }

    [Fact]
    public void AMealCountsWithItsLastBite()
    {
        _feeding.Serve();
        RunUntil(() => _feeding.Bites == _scene.Settings.FeedBites - 1);
        Assert.Null(_meters.LastCare);

        RunUntil(() => _feeding.Bites == _scene.Settings.FeedBites);

        Assert.Equal(Care.Meal, _meters.LastCare);
        Assert.Equal(60, _meters.Energy, 6);
    }

    [Fact]
    public void ACatchCountsOnce()
    {
        _scene.Play.Request();
        _scene.FramesUntil(() => _scene.Ball.IsWithRonda);
        Assert.Equal(Care.Catch, _meters.LastCare);
        double bond = _meters.Bond;

        _scene.FramesUntil(() => _scene.Pet.State == PetState.Idle);

        Assert.Equal(0.9, bond);
        Assert.Equal(bond, _meters.Bond);
    }

    [Fact]
    public void ABoneTripCostsEnergyAsHeSetsOutAndCountsOnceYouTakeTheBone()
    {
        _boneTrip.SendNow();
        RunUntil(() => _scene.Pet.State == PetState.FetchingBone);
        Assert.Equal(49.5, _meters.Energy, 6);

        RunUntil(() => _scene.Player.CurrentClip == ClipNames.BoneHoldLoop && _scene.Pet.State == PetState.WithBone);
        Assert.Null(_meters.LastCare);

        Coordinates bone = _scene.BoneSpot.BoneAt(_position, FetchScene.Window)!;
        _scene.GrabAndDrop.Press(bone, _position, FetchScene.Window);
        _scene.GrabAndDrop.Release(_position);

        Assert.Equal(Care.Bone, _meters.LastCare);
        Assert.Equal(49.5, _meters.Energy, 6);
    }

    private void RunUntil(Func<bool> done)
    {
        for (int i = 0; !done(); i++)
        {
            Assert.True(i < 4000, "it never happened");
            Run(1);
        }
    }

    private void Run(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            _scene.Time.Advance(_scene.Settings.TickInterval);
            if (_scene.Player.Tick())
            {
                _position = _feeding.Step(_position, FetchScene.WorkArea, FetchScene.Window);
                _stroking.Step();
                _performing.Step();
                _pawShaking.Step(_position, FetchScene.Window);
                _snacking.Step(_position, FetchScene.Window);
                _position = _boneTrip.Step(_position, FetchScene.WorkArea, [FetchScene.WorkArea], FetchScene.Window);
            }
        }
    }
}
