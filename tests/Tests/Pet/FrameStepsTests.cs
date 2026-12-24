using Core.Ground;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Play;

namespace Tests.Pet;

public class FrameStepsTests
{
    private static readonly TimeSpan WalkIsDue = TimeSpan.FromMinutes(4);
    private static readonly TimeSpan BoneIsDueToo = TimeSpan.FromMinutes(6);
    private static readonly TimeSpan HalfAMinute = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(0, PetState.Feeding)]
    [InlineData(1, PetState.BeingPetted)]
    [InlineData(2, PetState.DoingTrick)]
    [InlineData(3, PetState.Snacking)]
    [InlineData(4, PetState.Resting)]
    [InlineData(5, PetState.Fetching)]
    [InlineData(6, PetState.WaitingForThrow)]
    [InlineData(7, PetState.FetchingBone)]
    public void DoesWhatComesFirstWhenEverythingIsDueAtOnce(int skipped, PetState expected)
    {
        BoneScene scene = new(walksAround: true);
        Action[] inOrder =
        [
            scene.Feeding.Serve,
            scene.Stroking.Request,
            () => TeachHimToSpin(scene),
            scene.Snacking.Request,
            scene.Resting.Request,
            scene.BallPlay.Request,
            () => HoldTheBall(scene),
        ];
        foreach (Action ask in inOrder.Skip(skipped))
        {
            ask();
        }

        for (TimeSpan waited = TimeSpan.Zero; waited < BoneIsDueToo; waited += HalfAMinute)
        {
            scene.Time.Advance(HalfAMinute);
            scene.Clock.Step();
        }

        scene.Idle.Input();
        scene.NextFrame();

        Assert.Equal(expected, scene.Pet.State);
    }

    [Fact]
    public void LiesDownBeforeHeThrowsTheBall()
    {
        BoneScene scene = new();
        scene.Resting.Request();
        scene.BallPlay.Request();

        scene.NextFrame();

        Assert.Equal(PetState.Resting, scene.Pet.State);
        Assert.False(scene.Ball.IsOut);
    }

    [Fact]
    public void WalksWhenNothingElseIsDue()
    {
        BoneScene scene = new(walksAround: true);
        scene.Time.Advance(WalkIsDue);
        scene.Idle.Input();

        scene.NextFrame();

        Assert.Equal(PetState.Walk, scene.Pet.State);
    }

    [Fact]
    public void CrashesBeforeAWalkThatIsDue()
    {
        BoneScene scene = new(walksAround: true);
        scene.Time.Advance(WalkIsDue);
        scene.Idle.Input();
        scene.Meters.SetForDebugging(energy: 0, mood: 100);

        scene.NextFrame();

        Assert.Equal(PetState.Resting, scene.Pet.State);
    }

    [Fact]
    public void GoesOnWithHisBoneBeforeHeCrashes()
    {
        BoneScene scene = new();
        scene.Trip.SendNow();
        scene.RunUntil(PetState.WithBone);
        scene.PickUpAndDrop();
        Assert.Equal(PetState.Idle, scene.Pet.State);
        scene.Meters.SetForDebugging(energy: 0, mood: 100);

        scene.NextFrame();

        Assert.Equal(PetState.WithBone, scene.Pet.State);
    }

    [Fact]
    public void TakesAWalkThatIsDueBeforeHeLooksAtYou()
    {
        BoneScene scene = new(dogX: 0, walksAround: true);
        scene.Cursor.X = 0;
        scene.Meters.SetForDebugging(energy: 100, mood: 10);
        scene.Time.Advance(WalkIsDue);
        scene.Idle.Input();

        scene.NextFrame();

        Assert.Equal(PetState.Walk, scene.Pet.State);
    }

    [Fact]
    public void ForgetsAnOlderThrowBeforeHeWaitsForYours()
    {
        BoneScene scene = new();
        HoldTheBall(scene);
        scene.Time.Advance(TimeSpan.FromSeconds(1));

        scene.NextFrame();

        Assert.Equal(PetState.WaitingForThrow, scene.Pet.State);
        Assert.False(scene.Fetch.WantsBall);
    }

    [Fact]
    public void PutsAwayABallLeftAlone()
    {
        BoneScene scene = new();
        HoldTheBall(scene);
        _ = scene.Ball.Hold(new Coordinates(1500, FetchScene.Floor), FetchScene.WorkArea);
        scene.Menu.Open();
        scene.Ball.Release();

        scene.Run(scene.Settings.BallPutAwayAfter + TimeSpan.FromSeconds(10));

        Assert.False(scene.Ball.IsOut);
    }

    [Fact]
    public void KnowsAMonitorWithAFullscreenAppWhenHeGetsABone()
    {
        BoneScene scene = new(dogX: 1600, others: [BoneScene.RightMonitor]);
        PlayFullscreen(scene, new MonitorBounds(1920, 0, 3840, 1080));
        scene.Trip.SendNow();

        scene.NextFrame();

        Assert.Equal(PetState.FetchingBone, scene.Pet.State);
        Assert.Equal(Facing.Left, scene.Turning.Facing);
    }

    [Theory]
    [InlineData(false, PetState.Walk)]
    [InlineData(true, PetState.Idle)]
    public void DoesNotWalkOntoAMonitorWithAFullscreenApp(bool playing, PetState expected)
    {
        SpaceWithoutTaskbar narrow = new(0, 0, 200, 1032);
        BoneScene scene = new(dogX: 4, home: narrow, others: [new SpaceWithoutTaskbar(200, 0, 1920, 1032)], walksAround: true);
        if (playing)
        {
            PlayFullscreen(scene, new MonitorBounds(200, 0, 2120, 1080));
        }

        scene.Time.Advance(WalkIsDue);
        scene.Idle.Input();
        scene.NextFrame();

        Assert.Equal(expected, scene.Pet.State);
    }

    private static void TeachHimToSpin(BoneScene scene)
    {
        scene.Bones.Add(scene.Teaching.PriceOf(Trick.Spin));
        Assert.True(scene.Teaching.TryTeach(Trick.Spin));
    }

    private static void HoldTheBall(BoneScene scene)
    {
        scene.Ball.Throw(new Coordinates(900, 500), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.Ball.Grab(scene.Ball.Center);
    }

    private static void PlayFullscreen(BoneScene scene, MonitorBounds monitor)
    {
        scene.Foreground.Monitors = [monitor];
        scene.Foreground.PlayFullscreen(monitor);
        scene.Hiding.Check(FetchScene.Window.CenterOf(scene.Position));
    }
}
