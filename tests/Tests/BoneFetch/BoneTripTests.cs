using Core.Animation;
using Core.Ground;
using Core.Pet;

using Tests.Hiding;

namespace Tests.BoneFetch;

public class BoneTripTests
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(2);

    private static readonly string[] LyingClips = [ClipNames.BoneLieDown, ClipNames.BoneChewLoop, ClipNames.BonePlayLoop];

    [Fact]
    public void TheFirstThreeBonesOfTheDayTakeHalfTheWait()
    {
        BoneScene scene = new();
        foreach (int minutes in (int[])[5, 5, 5, 10, 10])
        {
            Assert.InRange(scene.RunUntil(PetState.FetchingBone).TotalMinutes, minutes, minutes + 0.05);
            TakeTheBone(scene);
        }
    }

    [Fact]
    public void CountsTheWaitFromWhenTheBoneIsTaken()
    {
        BoneScene scene = WithTheBone();
        scene.Run(TimeSpan.FromMinutes(20));

        scene.ClickOnTheBone();

        Assert.InRange(scene.RunUntil(PetState.FetchingBone).TotalMinutes, 5, 5.05);
    }

    [Fact]
    public void WaitsWhileTheMenuIsOpenAndGoesOnceItCloses()
    {
        BoneScene scene = new();
        scene.Menu.Open();
        scene.Run(LongestWait);
        Assert.Equal(PetState.Idle, scene.Pet.State);

        scene.Menu.Close();

        Assert.True(scene.RunUntil(PetState.FetchingBone) < TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void WaitsWhileHeIsHiddenAndGoesOnceHeIsBack()
    {
        BoneScene scene = new();
        scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        scene.Hiding.Check(scene.Position);
        scene.Run(LongestWait);
        Assert.Equal(PetState.Idle, scene.Pet.State);

        scene.Foreground.PlayFullscreen();
        scene.Hiding.Check(scene.Position);

        Assert.True(scene.RunUntil(PetState.FetchingBone) < TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void WaitsWhileHeIsBusy()
    {
        BoneScene scene = new();
        scene.Pet.Handle(PetEvent.WanderDue);
        scene.Run(LongestWait);
        Assert.Equal(PetState.Walk, scene.Pet.State);

        scene.Pet.Handle(PetEvent.Arrived);

        Assert.True(scene.RunUntil(PetState.FetchingBone) < TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void GoesAfterAWantedBallFirst()
    {
        BoneScene scene = new();
        scene.Menu.Open();
        scene.Run(LongestWait);
        scene.BallPlay.Request();
        scene.Menu.Close();

        scene.RunUntil(PetState.Fetching);
        scene.RunUntil(PetState.FetchingBone);

        Assert.True(scene.Started.IndexOf(ClipNames.StartRun) < scene.Started.IndexOf(ClipNames.BoneIdea));
    }

    [Theory]
    [InlineData(500, false, false, Facing.Left)]
    [InlineData(1400, false, false, Facing.Right)]
    [InlineData(500, true, false, Facing.Right)]
    [InlineData(1400, false, true, Facing.Left)]
    public void RunsToTheNearerEdgeWithNoMonitorBeyond(int dogX, bool monitorLeft, bool monitorRight, Facing expected)
    {
        BoneScene scene = new(dogX, others: Others(monitorLeft, monitorRight));

        scene.RunUntil(ClipNames.BoneIdea);
        Assert.Equal(expected, scene.Turning.Facing);

        scene.RunUntil(PetState.WithBone);
        Assert.Equal(expected == Facing.Left ? -BoneScene.Width : BoneScene.Main.Right, scene.Position.X);
    }

    [Fact]
    public void StaysWhenThereIsAMonitorBeyondBothEdges()
    {
        BoneScene scene = new(others: Others(true, true));

        scene.Run(TimeSpan.FromMinutes(15));

        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.DoesNotContain(ClipNames.BoneIdea, scene.Started);
    }

    [Theory]
    [InlineData(500, -BoneScene.Width)]
    [InlineData(1400, 1920)]
    public void StopsJustPastTheEdgeSoTheWindowsMarginStaysOnHisMonitor(int dogX, int outside)
    {
        const int margin = 160;
        BoneScene scene = new(dogX);
        scene.RunUntil(PetState.FetchingBone);
        scene.RunUntil(() => scene.Position.X == outside);

        TimeSpan gone = scene.RunUntil(() =>
        {
            Assert.True(scene.Position.X + BoneScene.Width + margin > BoneScene.Main.X && scene.Position.X - margin < BoneScene.Main.Right);
            return scene.Pet.State == PetState.WithBone;
        });

        Assert.InRange(gone.TotalSeconds, 1.5, 3.2);
        Assert.Equal([ClipNames.BoneIdea, ClipNames.StartRun, ClipNames.RunLoop], scene.Started.SkipWhile(clip => clip != ClipNames.BoneIdea).Distinct().Take(3));
    }

    [Theory]
    [InlineData(500, Facing.Right)]
    [InlineData(1400, Facing.Left)]
    public void TrotsBackInThroughTheSameEdgeUntilHeIsFullyOnTheScreen(int dogX, Facing inward)
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            BoneScene scene = new(dogX, seed: seed);
            scene.RunUntil(PetState.WithBone);
            int outside = scene.Position.X;
            Assert.Equal(inward, scene.Turning.Facing);

            scene.RunUntil(ClipNames.BoneHoldLoop);

            int loops = scene.Started.Count(clip => clip == ClipNames.BoneTrotLoop);
            Assert.InRange(loops, 4, 8);
            Assert.Equal(2 * ((36 * loops) + 9), Math.Abs(scene.Position.X - outside));
            Assert.InRange(scene.Position.X, 0, BoneScene.Main.Right - BoneScene.Width);
        }
    }

    [Fact]
    public void TrotsLessFarOnANarrowMonitor()
    {
        SpaceWithoutTaskbar narrow = new(0, 0, 300, 1032);
        BoneScene scene = new(50, home: narrow);
        scene.RunUntil(PetState.WithBone);

        scene.RunUntil(ClipNames.BoneHoldLoop);

        Assert.Equal(3, scene.Started.Count(clip => clip == ClipNames.BoneTrotLoop));
        Assert.InRange(scene.Position.X, 0, narrow.Right - BoneScene.Width);
    }

    [Fact]
    public void NeverStopsPlayingByHimself()
    {
        BoneScene scene = WithTheBone();
        scene.Started.Clear();
        Coordinates place = scene.Position;

        scene.Run(TimeSpan.FromMinutes(30), userIsActive: false);

        Assert.Equal(PetState.WithBone, scene.Pet.State);
        Assert.Equal(place, scene.Position);
        Assert.Contains(ClipNames.BoneToss, scene.Started);
        Assert.Contains(ClipNames.BoneChewLoop, scene.Started);
        Assert.Contains(ClipNames.BonePlayLoop, scene.Started);
        Assert.All(scene.Started, clip => Assert.StartsWith(ClipNames.BoneClipPrefix, clip));
    }

    [Fact]
    public void HoldsItBetweenTossesAndLiesDownFor3To6Loops()
    {
        BoneScene scene = WithTheBone();
        scene.Started.Clear();
        scene.Run(TimeSpan.FromMinutes(30));
        List<string> played = scene.Started;

        int lastLieDown = played.LastIndexOf(ClipNames.BoneLieDown);
        for (int i = 1; i < played.Count; i++)
        {
            if (played[i] is ClipNames.BoneToss or ClipNames.BoneLieDown)
            {
                Assert.Equal(ClipNames.BoneHoldLoop, played[i - 1]);
            }

            if (played[i] == ClipNames.BoneLieDown && i != lastLieDown)
            {
                List<string> loops = [.. played.Skip(i + 1).TakeWhile(clip => clip is ClipNames.BoneChewLoop or ClipNames.BonePlayLoop)];
                Assert.InRange(loops.Count, 3, 6);
                Assert.Equal([ClipNames.BoneGetUp, ClipNames.BoneHoldLoop], played.Skip(i + 1 + loops.Count).Take(2));
            }
        }
    }

    [Theory]
    [InlineData(ClipNames.BoneHoldLoop, ClipNames.BoneTaken)]
    [InlineData(ClipNames.BoneToss, ClipNames.BoneTaken)]
    [InlineData(ClipNames.BoneGetUp, ClipNames.BoneTaken)]
    [InlineData(ClipNames.BoneLieDown, ClipNames.BoneTakenLying)]
    [InlineData(ClipNames.BoneChewLoop, ClipNames.BoneTakenLying)]
    [InlineData(ClipNames.BonePlayLoop, ClipNames.BoneTakenLying)]
    public void AClickOnTheBoneTakesItAtOnceWithoutOpeningTheMenu(string during, string takenClip)
    {
        BoneScene scene = WithTheBone();
        scene.RunUntil(during);
        Coordinates bone = scene.Bone;

        scene.ClickOnTheBone();

        Assert.Equal(takenClip, scene.Player.CurrentClip);
        Assert.False(scene.Menu.IsOpen);
        Assert.Equal(1, scene.Bones.Count);
        Assert.Equal(bone, scene.Show.Step()!.BoneCenter);

        scene.RunUntil(PetState.Idle);
        Assert.Equal(takenClip, scene.Player.CurrentClip);
        scene.RunUntil(ClipNames.IdleLoop);
        Assert.Equal(1, scene.Bones.Count);
    }

    [Fact]
    public void AClickElsewhereOnHimOpensTheMenuAndHeKeepsTheBone()
    {
        foreach (string during in LyingClips.Append(ClipNames.BoneHoldLoop))
        {
            BoneScene scene = WithTheBone();
            scene.RunUntil(during);

            scene.ClickOnHisBack();

            Assert.True(scene.Menu.IsOpen);
            Assert.Equal(during, scene.Player.CurrentClip);
            Assert.Equal(PetState.WithBone, scene.Pet.State);
            Assert.Equal(0, scene.Bones.Count);
        }
    }

    [Fact]
    public void ClickedWhileHeTrotsInItIsTakenOnceHeStops()
    {
        BoneScene scene = new();
        scene.RunUntil(PetState.WithBone);
        scene.Run(TimeSpan.FromSeconds(1));
        Assert.Equal(ClipNames.BoneTrotLoop, scene.Player.CurrentClip);

        scene.ClickOnTheBone();
        scene.ClickOnTheBone();
        Assert.Equal(ClipNames.BoneTrotLoop, scene.Player.CurrentClip);
        Assert.Equal(0, scene.Bones.Count);

        scene.RunUntil(ClipNames.BoneTaken);
        Assert.Equal(ClipNames.BoneTrotStop, scene.Started[scene.Started.IndexOf(ClipNames.BoneTaken) - 2]);
        Assert.InRange(scene.Position.X, 0, BoneScene.Main.Right - BoneScene.Width);
        Assert.False(scene.Menu.IsOpen);

        scene.RunUntil(PetState.Idle);
        Assert.Equal(1, scene.Bones.Count);
    }

    [Fact]
    public void ASecondClickCannotTakeTheSameBoneTwice()
    {
        BoneScene scene = WithTheBone();
        Coordinates bone = scene.Bone;
        scene.ClickOnTheBone();

        scene.GrabAndDrop.Press(bone, scene.Position, Play.FetchScene.Window);
        scene.GrabAndDrop.Release(scene.Position);

        Assert.Equal(1, scene.Bones.Count);
    }

    [Fact]
    public void FeedWaitsUntilTheBoneIsTaken()
    {
        BoneScene scene = WithTheBone();
        scene.Feeding.Serve();
        scene.Run(TimeSpan.FromMinutes(1));
        Assert.Equal(PetState.WithBone, scene.Pet.State);

        scene.RunUntil(ClipNames.BoneHoldLoop);
        scene.ClickOnTheBone();

        Assert.True(scene.RunUntil(PetState.Feeding) < TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void HasItAgainAfterBeingPickedUp()
    {
        BoneScene scene = WithTheBone();

        scene.PickUpAndDrop();
        scene.RunUntil(ClipNames.BoneHoldLoop);

        Assert.Equal(PetState.WithBone, scene.Pet.State);
        Assert.Equal([ClipNames.Land, ClipNames.BoneHoldLoop], scene.Started.TakeLast(2));
        scene.ClickOnTheBone();
        Assert.Equal(1, scene.Bones.Count);
    }

    [Fact]
    public void HasItAgainWhenPickedUpWhileTrottingInWithIt()
    {
        BoneScene scene = new();
        scene.RunUntil(PetState.WithBone);
        scene.Run(TimeSpan.FromSeconds(1));

        scene.PickUpAndDrop();
        scene.RunUntil(ClipNames.BoneHoldLoop);

        Assert.Equal(PetState.WithBone, scene.Pet.State);
    }

    [Theory]
    [InlineData(ClipNames.BoneIdea)]
    [InlineData(ClipNames.RunLoop)]
    public void PickedUpBeforeHeHasItTheTripIsOffAndHeWaitsAgain(string during)
    {
        BoneScene scene = new();
        scene.RunUntil(during);

        scene.PickUpAndDrop();
        scene.RunUntil(ClipNames.IdleLoop);
        Assert.Equal(PetState.Idle, scene.Pet.State);

        Assert.InRange(scene.RunUntil(PetState.FetchingBone).TotalMinutes, 4.9, 5.05);
    }

    [Fact]
    public void BeingPickedUpBeforeATripDoesNotRestartTheWait()
    {
        BoneScene scene = new();
        scene.Run(TimeSpan.FromMinutes(4));

        scene.PickUpAndDrop();

        Assert.True(scene.RunUntil(PetState.FetchingBone) < TimeSpan.FromMinutes(1.1));
    }

    [Fact]
    public void SentNowHeClosesTheMenuAndGoesWithoutWaiting()
    {
        BoneScene scene = new();
        scene.Menu.Open();

        scene.Trip.SendNow();

        Assert.False(scene.Menu.IsOpen);
        Assert.True(scene.RunUntil(PetState.FetchingBone) < TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void SentNowWhileHeIsBusyHeGoesOnceHeIsFree()
    {
        BoneScene scene = new();
        scene.Pet.Handle(PetEvent.WanderDue);
        scene.Trip.SendNow();
        scene.Run(TimeSpan.FromSeconds(5));
        Assert.Equal(PetState.Walk, scene.Pet.State);

        scene.Pet.Handle(PetEvent.Arrived);

        Assert.True(scene.RunUntil(PetState.FetchingBone) < TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void SentNowWithTheBoneDoesNotStartAnotherTrip()
    {
        BoneScene scene = WithTheBone();
        scene.Trip.SendNow();

        scene.ClickOnTheBone();

        Assert.InRange(scene.RunUntil(PetState.FetchingBone).TotalMinutes, 5, 5.05);
    }

    private static void TakeTheBone(BoneScene scene)
    {
        scene.RunUntil(PetState.WithBone);
        scene.RunUntil(ClipNames.BoneHoldLoop);
        scene.ClickOnTheBone();
    }

    private static BoneScene WithTheBone()
    {
        BoneScene scene = new();
        scene.RunUntil(PetState.WithBone);
        scene.RunUntil(ClipNames.BoneHoldLoop);
        return scene;
    }

    private static List<SpaceWithoutTaskbar> Others(bool left, bool right)
    {
        List<SpaceWithoutTaskbar> others = [];
        if (left)
        {
            others.Add(BoneScene.LeftMonitor);
        }

        if (right)
        {
            others.Add(BoneScene.RightMonitor);
        }

        return others;
    }

    [Fact]
    public void StaysHomeWhileTiredAndGoesOnceHeIsRested()
    {
        BoneScene scene = new();
        scene.Meters.SetForDebugging(energy: 19, mood: 100);
        scene.Run(TimeSpan.FromMinutes(45));
        Assert.DoesNotContain(ClipNames.BoneIdea, scene.Started);

        scene.Meters.SetForDebugging(energy: 20, mood: 100);
        scene.Run(TimeSpan.FromSeconds(5));

        Assert.Contains(ClipNames.BoneIdea, scene.Started);
    }

    [Fact]
    public void CrashesOnlyOnceYouTakeTheBone()
    {
        BoneScene scene = new();
        scene.Trip.SendNow();
        scene.RunUntil(PetState.WithBone);
        scene.RunUntil(ClipNames.BoneHoldLoop);
        scene.Meters.SetForDebugging(energy: 0, mood: 100);
        scene.Run(TimeSpan.FromMinutes(1));
        Assert.Equal(PetState.WithBone, scene.Pet.State);

        scene.PickUpAndDrop();
        scene.Run(TimeSpan.FromSeconds(5));
        Assert.Equal(PetState.WithBone, scene.Pet.State);

        scene.RunUntil(ClipNames.BoneHoldLoop);
        scene.ClickOnTheBone();
        scene.RunUntil(PetState.Sleeping);

        Assert.Equal([ClipNames.BoneTaken, ClipNames.LieDown, ClipNames.DozeOff], scene.Started.TakeLast(3));
    }

    [Fact]
    public void StaysHomeWhileHisMoodIsLowAndTheWaitStandsStill()
    {
        BoneScene scene = new();
        scene.Meters.SetForDebugging(energy: 100, mood: 19);
        scene.Run(TimeSpan.FromMinutes(45));
        Assert.DoesNotContain(ClipNames.BoneIdea, scene.Started);

        scene.Meters.SetForDebugging(energy: 100, mood: 100);

        Assert.InRange(scene.RunUntil(ClipNames.BoneIdea).TotalMinutes, 5, 5.05);
    }

    [Fact]
    public void StaysHomeWhileHeIsHungry()
    {
        BoneScene scene = new();
        scene.Hunger.SetLastMeal(scene.Time.GetUtcNow() - TimeSpan.FromHours(7));
        scene.Run(TimeSpan.FromMinutes(45));
        Assert.DoesNotContain(ClipNames.BoneIdea, scene.Started);

        scene.Hunger.Ate();
        scene.Run(TimeSpan.FromSeconds(5));

        Assert.Contains(ClipNames.BoneIdea, scene.Started);
    }

    [Theory]
    [InlineData(0, 300)]
    [InlineData(50, 225)]
    [InlineData(100, 150)]
    public void GoesSoonerTheStrongerTheBond(double bond, int seconds)
    {
        BoneScene scene = new();
        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond);

        TimeSpan waited = scene.RunUntil(ClipNames.BoneIdea);

        Assert.InRange(waited, TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(seconds + 3));
    }

    [Fact]
    public void WaitsQuietlyFromTheEndOfHisFirstTossOrLyingLoopUntilTheBoneIsTaken()
    {
        BoneScene scene = WithTheBone();
        scene.RunUntil(() => scene.Player.CurrentClip is ClipNames.BoneToss or ClipNames.BoneChewLoop or ClipNames.BonePlayLoop);
        string first = scene.Player.CurrentClip;
        Assert.False(scene.Trip.WaitsQuietly);
        scene.RunUntil(() => scene.Player.CurrentFrame == Play.FetchScene.Clips.FramesOf(first) - 2);
        Assert.False(scene.Trip.WaitsQuietly);

        scene.RunUntil(() => scene.Player.CurrentFrame == 0);
        Assert.True(scene.Trip.WaitsQuietly);
        scene.PickUpAndDrop();
        scene.RunUntil(ClipNames.BoneHoldLoop);
        Assert.True(scene.Trip.WaitsQuietly);

        scene.ClickOnTheBone();
        Assert.False(scene.Trip.WaitsQuietly);
        Assert.False(scene.Trip.GivesPresent);
        scene.RunUntil(PetState.WithBone);
        Assert.False(scene.Trip.WaitsQuietly);
    }
}
