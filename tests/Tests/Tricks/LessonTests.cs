using Core.Animation;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Stats;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Hiding;
using Tests.Play;

namespace Tests.Tricks;

public class LessonTests
{
    private static readonly SignShow Sign = SignFile.Show;

    public static TheoryData<Trick> EveryTrick => [.. Enum.GetValues<Trick>()];

    [Theory]
    [MemberData(nameof(EveryTrick))]
    public void AFailSpendsTheBonesAndTeachesNothing(Trick trick)
    {
        BoneScene scene = Teach(trick, learns: false, bones: 30);

        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.False(scene.Known.Knows(trick));
        Assert.Empty(scene.Store.Saved.Tricks);
        Assert.Equal(30 - scene.Teaching.PriceOf(trick), scene.Bones.Count);
        Assert.Null(scene.Teaching.Praised);
        Assert.False(scene.SnackOffer.IsOpen);
    }

    [Fact]
    public void AfterAFailHeCanBeTaughtAgainForTheFullPrice()
    {
        BoneScene scene = Teach(Trick.GivePaw, learns: false, bones: 6);
        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.True(scene.Teaching.TryTeach(Trick.GivePaw));

        Assert.Equal(0, scene.Bones.Count);
    }

    [Fact]
    public void AFailedTryIsSavedAtOnceForThatTrickAndForgottenOnceHeLearnsIt()
    {
        BoneScene scene = Teach(Trick.GivePaw, learns: false, bones: 6);
        Assert.Equal(1, Assert.Single(scene.Store.Saved.FailedTries, each => each.Key == Trick.GivePaw).Value);
        scene.RunUntil(() => scene.Performing.CanAsk);
        _ = scene.Teaching.TryTeach(Trick.GivePaw);

        KnownTricks afterARestart = new(scene.Store);
        Assert.Equal(2, afterARestart.FailedTriesAt(Trick.GivePaw));
        Assert.Equal(0, afterARestart.FailedTriesAt(Trick.Spin));

        afterARestart.Learn(Trick.GivePaw);
        Assert.Empty(scene.Store.Saved.FailedTries);
    }

    [Theory]
    [MemberData(nameof(EveryTrick))]
    public void ALearnedTrickIsSavedAtOnceAndPraisedAfterTheSign(Trick trick)
    {
        BoneScene scene = Teach(trick, learns: true);
        List<Trick> finished = [];
        scene.Performing.Finished += finished.Add;
        Assert.Equal([trick], scene.Store.Saved.Tricks);

        scene.RunUntil(ClipNames.SignGladOver);
        Assert.Empty(finished);
        Assert.Null(scene.Teaching.Praised);
        Assert.Equal(PetState.DoingTrick, scene.Pet.State);
        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.Equal([trick], finished);
        Assert.Equal(trick, scene.Teaching.Praised);
        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.True(scene.SnackOffer.IsOpen);
    }

    [Theory]
    [InlineData(Trick.GivePaw, ClipNames.FailGivePaw)]
    [InlineData(Trick.Spin, ClipNames.FailSpin)]
    [InlineData(Trick.RollOver, ClipNames.FailRollOver)]
    [InlineData(Trick.HighFive, ClipNames.FailHighFive)]
    public void HisFailClipReplacesTheWholeTrick(Trick trick, string fail)
    {
        BoneScene scene = Teach(trick, learns: false);

        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.Equal([fail, ClipNames.SignSad, ClipNames.SignSadOver], scene.Started.Where(clip => clip != ClipNames.IdleLoop));
    }

    [Fact]
    public void AFailedKissKeepsItsRunAndItsTurn()
    {
        BoneScene scene = Teach(Trick.Kiss, learns: false);

        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.Contains(ClipNames.RunLoop, scene.Started);
        Assert.DoesNotContain(ClipNames.KissShow, scene.Started);
        Assert.Equal([ClipNames.StopRun, ClipNames.KissTurn, ClipNames.FailKiss, ClipNames.SignSad, ClipNames.SignSadOver], scene.Started.Where(clip => clip != ClipNames.IdleLoop).TakeLast(5));
    }

    [Theory]
    [InlineData(500, Facing.Left, 2 * 2)]
    [InlineData(1228, Facing.Right, 1920 - 192 - (2 * 2))]
    public void AFailedBackflipStartsAtTheWallAndEndsFacingAwayFromIt(int from, Facing wall, int endsAt)
    {
        BoneScene scene = Teach(Trick.Backflip, learns: false, from: from);

        scene.RunUntil(ClipNames.FailBackflip);
        Assert.Equal(wall == Facing.Left ? 126 * 2 : 1920 - 192 - (126 * 2), scene.Position.X);
        while (scene.Player.CurrentClip == ClipNames.FailBackflip)
        {
            Assert.Equal(wall, scene.Turning.Facing);
            scene.Run(scene.Settings.TickInterval);
        }

        Assert.Equal(wall.Opposite(), scene.Turning.Facing);
        Assert.Equal(new Coordinates(endsAt, FetchScene.StandingTop), scene.Position);
        scene.RunUntil(() => scene.Performing.CanAsk);
        Assert.Equal(wall.Opposite(), scene.Turning.Facing);
        Assert.Single(scene.Started, ClipNames.StartRun);
        Assert.DoesNotContain(ClipNames.TrickFlip, scene.Started);
    }

    [Theory]
    [InlineData(500, 500 - 18)]
    [InlineData(5, 0)]
    public void AFailedHighFiveMovesHimForwardButNotOffTheScreen(int from, int endsAt)
    {
        BoneScene scene = Teach(Trick.HighFive, learns: false, from: from);

        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.Equal(endsAt, scene.Position.X);
    }

    [Theory]
    [MemberData(nameof(EveryTrick))]
    public void AFailOnlyTiresHim(Trick trick)
    {
        BoneScene scene = Teach(trick, learns: false);
        Meters meters = scene.Meters;
        meters.SetForDebugging(energy: 80, mood: 50, bond: 10);
        int food = scene.Hunger.Food;
        List<Trick> failed = [];
        scene.Performing.Failed += each =>
        {
            failed.Add(each);
            double before = meters.Energy;
            meters.GetTiredFrom(each);
            Assert.Equal(scene.Settings.EnergyFromTrick[trick], meters.Energy - before, tolerance: 0.1);
        };

        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.Equal([trick], failed);
        Assert.Null(meters.LastCare);
        Assert.InRange(meters.Mood, 49, 50);
        Assert.Equal(10, meters.Bond);
        Assert.Equal(food, scene.Hunger.Food);
    }

    [Theory]
    [InlineData(Trick.Spin, true, ClipNames.HappySpin, 66 - 26)]
    [InlineData(Trick.GivePaw, true, ClipNames.PawDown, 0)]
    [InlineData(Trick.Kiss, true, ClipNames.KissWag, 68 - 13)]
    [InlineData(Trick.RollOver, false, ClipNames.FailRollOver, 178 - 26)]
    public void TheSignStartsShortlyBeforeHisLastClipEnds(Trick trick, bool learns, string clip, int frame)
    {
        BoneScene scene = Teach(trick, learns);

        scene.RunUntil(() => scene.TrickSign.Look is not null);

        Assert.Equal(clip, scene.Player.CurrentClip);
        Assert.InRange(scene.Player.CurrentFrame, frame, frame + 1);
    }

    [Theory]
    [InlineData(true, ClipNames.SignGlad, ClipNames.SignGladOver)]
    [InlineData(false, ClipNames.SignSad, ClipNames.SignSadOver)]
    public void HeIsIdleWhileItRisesReactsWhenItIsUpAndGetsOverItAsItDrops(bool learns, string react, string over)
    {
        BoneScene scene = Teach(Trick.Spin, learns);
        List<string> clips = [];
        scene.TrickSign.Changed += () => clips.Add(scene.Player.CurrentClip);

        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.All(clips[26..Sign.ReactFrame(learns)], clip => Assert.Equal(ClipNames.IdleLoop, clip));
        Assert.All(clips[Sign.ReactFrame(learns)..Sign.DropFrame], clip => Assert.Equal(react, clip));
        Assert.Equal(over, clips[Sign.DropFrame]);
        Assert.Equal(Sign.EndFrame + 1, clips.Count);
        Assert.Null(scene.TrickSign.Look);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheSignsSoundsComeAtTheirFrames(bool learns)
    {
        BoneScene scene = Teach(Trick.RollOver, learns);
        int frame = -1;
        List<(int, SignSound)> sounds = [];
        scene.TrickSign.Changed += () => frame++;
        scene.TrickSign.Sounded += sound => sounds.Add((frame + 1, sound));

        scene.RunUntil(() => scene.Performing.CanAsk);

        Assert.Equal(
            [
                (0, new SignSound("sign_shake")),
                (36, new SignSound("sign_push")),
                (46, new SignSound("sign_push")),
                (57, new SignSound("sign_push", 1.2)),
                learns ? (72 + 6, new SignSound("sign_rosette")) : (72 + 12, new SignSound("sign_nail")),
                (72 + 160, new SignSound("sign_drop")),
            ],
            sounds);
    }

    [Theory]
    [MemberData(nameof(EveryTrick))]
    public void AKnownTrickNeverFailsOrShowsASign(Trick trick)
    {
        BoneScene scene = new(learns: false);
        scene.Known.Learn(trick);
        List<Trick> finished = [];
        scene.Performing.Finished += finished.Add;
        scene.Performing.Failed += _ => Assert.Fail("a known trick failed");
        scene.TrickSign.Changed += () => Assert.Fail("a sign came up");

        scene.Performing.Request(trick);
        scene.RunUntil(() => finished.Count == 1);
        scene.Run(TimeSpan.FromSeconds(3));

        Assert.Equal(trick, Assert.Single(finished));
        Assert.DoesNotContain(TrickClips.FailOf(trick), scene.Started);
    }

    [Theory]
    [InlineData(ClipNames.FailSpin, false)]
    [InlineData(ClipNames.SignSad, false)]
    [InlineData(ClipNames.SignSadOver, false)]
    [InlineData(ClipNames.HappySpin, true)]
    [InlineData(ClipNames.SignGlad, true)]
    public void AGrabEndsEverythingAtOnceAndTheResultStays(string during, bool learns)
    {
        BoneScene scene = Teach(Trick.Spin, learns);
        List<SignSound> sounds = [];
        scene.Performing.Finished += _ => Assert.Fail("it counted");
        scene.Performing.Failed += _ => Assert.Fail("it counted");
        scene.RunUntil(during);
        scene.TrickSign.Sounded += sounds.Add;

        scene.Pet.Handle(PetEvent.DragStarted);

        AssertAllGone(scene, learns);
        scene.Pet.Handle(PetEvent.Dropped);
        scene.Pet.Handle(PetEvent.Landed);
        scene.Run(TimeSpan.FromSeconds(10));
        AssertAllGone(scene, learns);
        Assert.Empty(sounds);
        Assert.True(scene.Performing.CanAsk);
    }

    [Theory]
    [InlineData(Trick.Spin, ClipNames.FailSpin, false)]
    [InlineData(Trick.Spin, ClipNames.SignSad, false)]
    [InlineData(Trick.Kiss, ClipNames.SignGlad, true)]
    [InlineData(Trick.GivePaw, ClipNames.PawOfferLoop, true)]
    public void AFullscreenAppEndsEverythingAtOnceAndTheResultStays(Trick trick, string during, bool learns)
    {
        BoneScene scene = Teach(trick, learns);
        scene.RunUntil(during);

        HideHim(scene);

        AssertAllGone(scene, learns, trick);
        Assert.Equal(ClipNames.IdleLoop, scene.Player.CurrentClip);
        Assert.Equal(PetState.Idle, scene.Pet.State);
        scene.Started.Clear();
        scene.Run(TimeSpan.FromSeconds(10));
        Assert.All(scene.Started, clip => Assert.Equal(ClipNames.IdleLoop, clip));
    }

    [Theory]
    [InlineData(true, ClipNames.TrickFlip, 14)]
    [InlineData(false, ClipNames.FailBackflip, 30)]
    public void AFullscreenAppInTheMiddleOfABackflipPutsHimBackOnTheFloor(bool learns, string clip, int frame)
    {
        BoneScene scene = Teach(Trick.Backflip, learns);
        scene.RunUntil(() => scene.Player.CurrentClip == clip && scene.Player.CurrentFrame == frame);
        Assert.NotEqual(FetchScene.StandingTop, scene.Position.Y);

        HideHim(scene);
        scene.Run(TimeSpan.FromSeconds(1));

        Assert.Equal(FetchScene.StandingTop, scene.Position.Y);
        Assert.InRange(scene.Position.X, 0, 1920 - BoneScene.Width);
    }

    private static BoneScene Teach(Trick trick, bool learns, int bones = 25, int from = 500)
    {
        BoneScene scene = new(from, learns: learns);
        scene.Bones.Add(bones);
        scene.Run(scene.Settings.PaceFrame);
        scene.Started.Clear();
        Assert.True(scene.Teaching.TryTeach(trick));
        return scene;
    }

    private static void HideHim(BoneScene scene)
    {
        scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        scene.Hiding.Check(FetchScene.Window.CenterOf(scene.Position));
        Assert.True(scene.Hiding.IsHidden);
    }

    private static void AssertAllGone(BoneScene scene, bool learns, Trick trick = Trick.Spin)
    {
        Assert.Null(scene.TrickSign.Look);
        Assert.Null(scene.TrickSign.Strip);
        Assert.Equal(0, scene.TrickSign.Hop);
        Assert.Null(scene.Raven.Look);
        Assert.Null(scene.Performing.Lesson);
        Assert.Null(scene.Teaching.Learning);
        Assert.Equal(learns, scene.Known.Knows(trick));
    }
}
