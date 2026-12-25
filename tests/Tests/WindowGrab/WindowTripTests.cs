using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.WindowGrab;

using Tests.BoneFetch;
using Tests.Play;
using Tests.Settings;

namespace Tests.WindowGrab;

public class WindowTripTests
{
    private const int Top = FetchScene.StandingTop;
    private const nint Id = 7;

    [Fact]
    public void GrabsAWindowWhenFullOfEnergyAndLeftAlone()
    {
        BoneScene scene = Scene(sent: false);
        WaitOnTheClock(scene, scene.Settings.WindowGrabAfter - TimeSpan.FromMinutes(1));
        scene.NextFrame();
        Assert.NotEqual(PetState.GrabbingWindow, scene.Pet.State);

        WaitOnTheClock(scene, TimeSpan.FromMinutes(1));
        scene.NextFrame();

        Assert.Equal(PetState.GrabbingWindow, scene.Pet.State);
    }

    [Fact]
    public void LeavesWindowsAloneWhenNotFullOfEnergy()
    {
        BoneScene scene = Scene(sent: false);
        WaitOnTheClock(scene, scene.Settings.WindowGrabAfter);
        scene.Meters.SetForDebugging(scene.Settings.WindowGrabEnergyFrom - 1, mood: 80);
        scene.NextFrame();
        Assert.NotEqual(PetState.GrabbingWindow, scene.Pet.State);

        scene.Meters.SetForDebugging(scene.Settings.WindowGrabEnergyFrom + 1, mood: 80);
        scene.NextFrame();

        Assert.Equal(PetState.GrabbingWindow, scene.Pet.State);
    }

    [Fact]
    public void WaitsAgainAfterYouOpenedHisMenu()
    {
        BoneScene scene = Scene(sent: false);
        WaitOnTheClock(scene, scene.Settings.WindowGrabAfter - TimeSpan.FromMinutes(1));
        scene.Menu.Open();
        scene.Menu.Close();
        WaitOnTheClock(scene, scene.Settings.WindowGrabAfter - TimeSpan.FromMinutes(1));

        scene.NextFrame();

        Assert.NotEqual(PetState.GrabbingWindow, scene.Pet.State);
    }

    [Fact]
    public void LeavesWindowsAloneWhenNobodyIsAtThePc()
    {
        BoneScene scene = Scene(sent: false);
        scene.Time.Advance(TimeSpan.FromMinutes(31));

        scene.NextFrame();

        Assert.NotEqual(PetState.GrabbingWindow, scene.Pet.State);
    }

    [Fact]
    public void WaitsBeforeTheNextWindow()
    {
        BoneScene scene = Scene(sent: false);
        WaitOnTheClock(scene, scene.Settings.WindowGrabAfter);
        scene.NextFrame();
        RunToTheEnd(scene);
        scene.Run(TimeSpan.FromSeconds(5));
        Assert.NotEqual(PetState.GrabbingWindow, scene.Pet.State);

        WaitOnTheClock(scene, scene.Settings.WindowGrabEvery);
        scene.NextFrame();

        Assert.Equal(PetState.GrabbingWindow, scene.Pet.State);
    }

    [Theory]
    [InlineData(1, Facing.Left, 55)]
    [InlineData(1, Facing.Right, 55)]
    [InlineData(1, Facing.Left, 25)]
    [InlineData(1, Facing.Right, -5)]
    [InlineData(0, Facing.Left, 35)]
    [InlineData(0, Facing.Right, 25)]
    [InlineData(0, Facing.Left, 80)]
    [InlineData(0, Facing.Right, 80)]
    public void TheWindowFollowsHisTeeth(double walkOffChance, Facing facing, int bottomRow)
    {
        bool walksOff = walkOffChance == 1;
        bool bitesLeftEdge = walksOff == (facing == Facing.Left);
        BoneScene scene = Scene(walkOffChance, bottomRow, dogX: bitesLeftEdge ? 500 : 1150);
        AppWindow before = Window(scene);
        scene.RunUntil(PetState.GrabbingWindow);

        scene.RunUntil(() => scene.Player.CurrentClip is ClipNames.WindowWalkLoop or ClipNames.WindowBackLoop);
        int checkedFrames = 0;
        while (scene.Player.CurrentClip != ClipNames.WindowLetGo)
        {
            (string clip, int frame) = (scene.Player.CurrentClip, scene.Player.CurrentFrame);
            Assert.Equal(facing, scene.Turning.Facing);
            SpritePoint teeth = FetchScene.Clips.TeethPointOf(clip, frame)!;
            double teethX = scene.Position.X + (2 * (facing == Facing.Left ? teeth.X : 96 - teeth.X));
            double past = 2 * (walksOff ? 8 : -4) * (facing == Facing.Left ? -1 : 1);
            AppWindow window = Window(scene);
            Assert.Equal(teethX + past, bitesLeftEdge ? window.Left : window.Right, 2.0);
            Assert.Equal(bottomRow == 80 ? before.Bottom : scene.Position.Y + (2 * teeth.Y), window.Bottom, 2.0);
            Assert.True(window.IsWithin(FetchScene.WorkArea));
            checkedFrames++;
            scene.Run(scene.Settings.TickInterval);
        }

        Assert.True(checkedFrames > 20);
        bool wentLeft = walksOff == (facing == Facing.Left);
        Assert.Equal(wentLeft, Window(scene).Left < before.Left);
        RunToTheEnd(scene);
        Assert.Equal(Top, scene.Position.Y);
    }

    [Theory]
    [InlineData(1, 55)]
    [InlineData(1, -5)]
    [InlineData(0, 25)]
    public void TheWindowDoesNotJumpWhenHeBitesIt(double walkOffChance, int bottomRow)
    {
        BoneScene scene = Scene(walkOffChance, bottomRow);
        AppWindow before = Window(scene);

        scene.RunUntil(() => scene.Windows.Moves.Count > 0);

        Assert.InRange(Math.Abs(scene.Windows.Moves[0].X - before.Left), 0, 24);
        Assert.InRange(Math.Abs(scene.Windows.Moves[0].Y - before.Top), 0, 24);
    }

    [Fact]
    public void LetsGoWhenYouTakeTheWindow()
    {
        Action<BoneScene>[] takes =
        [
            scene => scene.Windows.Change(Id, window => window with { Left = window.Left + 60, Right = window.Right + 60 }),
            scene => scene.Windows.Change(Id, window => window with { Right = window.Right + 60 }),
            scene => scene.Windows.Change(Id, window => window with { IsForeground = true }),
            scene => scene.Windows.FrontToBack.Clear(),
            scene => scene.Windows.RefusesToMove = true,
            scene => scene.ClickOnHisBack(),
            scene => scene.Menu.Open(),
            scene => scene.User.Change(scene.User.Value with { GrabsWindows = false }),
        ];
        foreach (Action<BoneScene> take in takes)
        {
            BoneScene scene = Scene(walkOffChance: 1);
            scene.RunUntil(ClipNames.WindowWalkLoop);

            take(scene);
            int moves = scene.Windows.Moves.Count;
            scene.Run(2 * scene.Settings.TickInterval);

            Assert.Equal(ClipNames.WindowLetGo, scene.Player.CurrentClip);
            RunToTheEnd(scene);
            Assert.Equal(moves, scene.Windows.Moves.Count);
        }
    }

    [Fact]
    public void KeepsPullingAWindowThatIsAFewMovesBehind()
    {
        BoneScene scene = Scene(walkOffChance: 1);
        scene.RunUntil(ClipNames.WindowWalkLoop);
        Coordinates late = scene.Windows.Moves[^4];
        scene.Windows.Change(Id, window => window with { Left = late.X, Top = late.Y, Right = late.X + window.Width, Bottom = late.Y + window.Height });

        scene.Run(scene.Settings.TickInterval);

        Assert.Equal(ClipNames.WindowWalkLoop, scene.Player.CurrentClip);
    }

    [Theory]
    [InlineData(ClipNames.StartWalk)]
    [InlineData(ClipNames.WalkLoop)]
    [InlineData(ClipNames.StopWalk)]
    [InlineData(ClipNames.WindowSpot)]
    public void GivesUpOnTheWayWhenTheWindowCloses(string clip)
    {
        BoneScene scene = Scene();
        scene.RunUntil(clip);

        scene.Windows.FrontToBack.Clear();
        RunToTheEnd(scene);

        Assert.DoesNotContain(ClipNames.WindowRear, scene.Started);
        Assert.Empty(scene.Windows.Moves);
    }

    [Fact]
    public void StopsWhenTheMenuOpensOnTheLastFrameOfAClip()
    {
        BoneScene scene = Scene();
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.StopWalk && scene.Player.CurrentFrame == 7);

        scene.Menu.Open();
        scene.Run(TimeSpan.FromSeconds(1));

        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void LandsWhenHeLetsGoInTheAir()
    {
        BoneScene scene = Scene(bottomRow: -5);
        scene.RunUntil(() => scene.Position.Y < Top - 40);

        scene.Windows.FrontToBack.Clear();
        RunToTheEnd(scene);

        Assert.Equal(Top, scene.Position.Y);
    }

    [Fact]
    public void TheWindowStaysWhereItIsWhenYouGrabHim()
    {
        BoneScene scene = Scene(walkOffChance: 1);
        scene.RunUntil(ClipNames.WindowWalkLoop);
        AppWindow before = Window(scene);

        scene.PickUpAndDrop();
        scene.Run(TimeSpan.FromSeconds(5));

        Assert.Equal(before, Window(scene));
        Assert.NotEqual(PetState.GrabbingWindow, scene.Pet.State);
    }

    [Fact]
    public void NeverGrabsWithTheSwitchOff()
    {
        BoneScene scene = Scene(sent: false);
        scene.User.Change(scene.User.Value with { GrabsWindows = false });
        WaitOnTheClock(scene, scene.Settings.WindowGrabAfter);
        scene.WindowTrip.SendNow();

        scene.NextFrame();

        Assert.NotEqual(PetState.GrabbingWindow, scene.Pet.State);
    }

    private static BoneScene Scene(double walkOffChance = 1, int bottomRow = 25, int dogX = 500, bool sent = true)
    {
        RondaSettings settings = CalmSettings.NoBlinksOrFidgets with
        {
            WindowWalkOffChance = walkOffChance,
            WindowShakeChance = 1,
            BoneEveryWhenLowest = TimeSpan.FromDays(1),
            BoneEveryWhenHappiest = TimeSpan.FromDays(1),
        };
        BoneScene scene = new(dogX, settings: settings);
        int bottom = Top + (2 * bottomRow);
        scene.Windows.FrontToBack.Add(new AppWindow(Id, 700, bottom - 500, 1200, bottom));
        if (sent)
        {
            scene.WindowTrip.SendNow();
        }

        return scene;
    }

    private static AppWindow Window(BoneScene scene)
    {
        return scene.Windows.Find(Id)!;
    }

    private static void WaitOnTheClock(BoneScene scene, TimeSpan wait)
    {
        scene.Time.Advance(wait);
        scene.Idle.Input();
    }

    private static void RunToTheEnd(BoneScene scene)
    {
        TimeSpan took = scene.RunUntil(() => scene.Pet.State != PetState.GrabbingWindow);
        Assert.True(took < TimeSpan.FromSeconds(40));
    }
}
