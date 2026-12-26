using System.Text.Json;

using Core.Animation;
using Core.Settings;

namespace Tests.Animation;

public class ClipCatalogTests
{
    private static readonly string RealFile = Path.Combine(AppContext.BaseDirectory, "Animation", "ronda_anim.json");

    [Fact]
    public void ReadsHowManyFramesEachClipHas()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "wag": { "frames": 3, "loop": true }, "nap": { "frames": 7, "loop": false } } }""");

        Assert.Equal(3, clips.FramesOf("wag"));
        Assert.Equal(7, clips.FramesOf("nap"));
    }

    [Fact]
    public void ReadsEachFramesScruffAndLowestRow()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "hang": { "frames": 2, "loop": true, "anchor": [[47.0, 28.0], [45.5, 30.0]], "lowestRow": [94, 93] } } }""");

        Assert.Equal(new SpritePoint(45.5, 30.0), clips.AnchorOf("hang", 1));
        Assert.Equal(93, clips.LowestRowOf("hang", 1));
    }

    [Fact]
    public void ReadsHowFarEachFrameMoves()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "trot": { "frames": 3, "movePxPerFrame": [0.5, 2, 4] }, "wag": { "frames": 3 } } }""");

        Assert.Equal(2, clips.MoveOf("trot", 1));
        Assert.Equal(6.5, clips.DistanceOf("trot"));
        Assert.Equal(0, clips.MoveOf("wag", 1));
        Assert.Equal(0, clips.DistanceOf("wag"));
    }

    [Fact]
    public void ReadsHowFarEachFrameRises()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "flip": { "frames": 3, "moveUpPxPerFrame": [0, 8, -8] }, "wag": { "frames": 3 } } }""");

        Assert.Equal(-8, clips.RiseOf("flip", 2));
        Assert.Equal(0, clips.RiseOf("wag", 1));
    }

    [Fact]
    public void ReadsEachClipsOwnSpeed()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "trot": { "frames": 3, "fps": 16 }, "wag": { "frames": 3 } } }""");

        Assert.Equal(TimeSpan.FromMilliseconds(62.5), clips.FrameDurationOf("trot"));
        Assert.Equal(TimeSpan.FromMilliseconds(125), clips.FrameDurationOf("wag"));
    }

    [Fact]
    public void HasNoScruffOrLowestRowForClipsWithoutThem()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "wag": { "frames": 3, "loop": true } } }""");

        Assert.Null(clips.AnchorOf("wag", 0));
        Assert.Null(clips.LowestRowOf("wag", 0));
    }

    [Fact]
    public void ReadsWhereTheBallIsInHisMouthAndWhenHeCatchesIt()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "snap": { "frames": 3, "ballX": [null, 8.2, 11.3], "ballY": [null, 52.1, 51.4], "catchFrame": 1 }, "wag": { "frames": 2 } } }""");

        Assert.Null(clips.BallPointOf("snap", 0));
        Assert.Equal(new SpritePoint(11.3, 51.4), clips.BallPointOf("snap", 2));
        Assert.Equal(1, clips.CatchFrameOf("snap"));
        Assert.Null(clips.BallPointOf("wag", 1));
        Assert.Null(clips.CatchFrameOf("wag"));
    }

    [Fact]
    public void HasTheBoneOnEveryFrameFromTheTrotInUntilItIsTaken()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));
        string[] withBone = [ClipNames.BoneTrotLoop, ClipNames.BoneTrotStop, ClipNames.BoneHoldLoop, ClipNames.BoneToss, ClipNames.BoneLieDown, ClipNames.BoneChewLoop, ClipNames.BonePlayLoop, ClipNames.BoneGetUp];
        string[] without = [ClipNames.BoneIdea, ClipNames.BoneTaken, ClipNames.BoneTakenLying, ClipNames.IdleLoop];

        Assert.All(withBone, clip => Assert.All(Enumerable.Range(0, clips.FramesOf(clip)), frame => Assert.NotNull(clips.BonePointOf(clip, frame))));
        Assert.All(without, clip => Assert.All(Enumerable.Range(0, clips.FramesOf(clip)), frame => Assert.Null(clips.BonePointOf(clip, frame))));
        Assert.Equal(new SpritePoint(15, 56), clips.BonePointOf(ClipNames.BoneHoldLoop, 0));
    }

    [Fact]
    public void HasTheRopeInHisMouthWheneverHePulls()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));
        string[] pulling = [ClipNames.TugLoop, ClipNames.TugUpLoop, ClipNames.TugShake, ClipNames.TugUpShake];

        Assert.All(pulling, clip => Assert.All(Enumerable.Range(0, clips.FramesOf(clip)), frame => Assert.NotNull(clips.RopePointOf(clip, frame))));
        Assert.Equal(1, clips.PullOf(ClipNames.TugLoop, 3));
        Assert.Equal(0, clips.PullOf(ClipNames.TugBackLoop, 3));
        Assert.Null(clips.RopePointOf(ClipNames.RopePick, 3));
        Assert.NotNull(clips.RopePointOf(ClipNames.RopePick, 4));
    }

    [Fact]
    public void EveryCatchHasTheBallInHisMouthFromItsCatchFrameAndRunsAtTheRunsSpeed()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));
        TimeSpan runFrame = clips.FrameDurationOf(ClipNames.RunLoop);

        Assert.Equal(runFrame, clips.FrameDurationOf(ClipNames.StartRun));
        foreach (string catchClip in new RondaSettings().BallThrowWeights.Keys)
        {
            int catchFrame = Assert.NotNull(clips.CatchFrameOf(catchClip));
            Assert.Null(clips.BallPointOf(catchClip, catchFrame - 1));
            for (int frame = catchFrame; frame < clips.FramesOf(catchClip); frame++)
            {
                Assert.NotNull(clips.BallPointOf(catchClip, frame));
            }

            Assert.Equal(runFrame, clips.FrameDurationOf(catchClip));
        }

        Assert.NotNull(clips.BallPointOf(ClipNames.BallHoldLoop, 0));
        Assert.NotNull(clips.BallPointOf(ClipNames.BallDrop, clips.FramesOf(ClipNames.BallDrop) - 1));
    }

    [Fact]
    public void ReadsTheRealAnimationFile()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(12, clips.FramesOf(ClipNames.IdleLoop));
        Assert.Equal(8, clips.FramesOf(ClipNames.DraggedLoop));
        Assert.Equal(9, clips.FramesOf(ClipNames.Land));
        Assert.Equal(new SpritePoint(45.8, 37.6), clips.AnchorOf(ClipNames.PickUp, 0));
        Assert.Equal(new SpritePoint(47.0, 28.0), clips.AnchorOf(ClipNames.DraggedLoop, 0));
        Assert.Equal(94, clips.LowestRowOf(ClipNames.DraggedLoop, 0));
        Assert.Equal(6, clips.DistanceOf(ClipNames.StartWalk));
        Assert.Equal(32, clips.DistanceOf(ClipNames.WalkLoop));
        Assert.Equal(6, clips.DistanceOf(ClipNames.StopWalk));
        Assert.Equal(TimeSpan.FromMilliseconds(125), clips.FrameDurationOf(ClipNames.IdleLoop));
        Assert.Equal(TimeSpan.FromMilliseconds(62.5), clips.FrameDurationOf(ClipNames.WalkLoop));
        foreach (string fidget in new RondaSettings().FidgetWeights.Keys)
        {
            Assert.True(clips.FramesOf(fidget) > 0, fidget);
        }
    }

    [Fact]
    public void HasEveryClipTheAppPlays()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        string[] names = [ClipNames.IdleLoop, ClipNames.IdleBlink, ClipNames.PickUp, ClipNames.DraggedLoop, ClipNames.DraggedBlink, ClipNames.Regrab, ClipNames.FallStart, ClipNames.FallLoop, ClipNames.Land, ClipNames.StartWalk, ClipNames.WalkLoop, ClipNames.StopWalk, ClipNames.BowlLands, ClipNames.EatStart, ClipNames.EatLoop, ClipNames.LickBowl, ClipNames.PushLoop, ClipNames.PushEnd];
        foreach (string name in names)
        {
            Assert.True(clips.FramesOf(name) > 0, name);
        }
    }

    [Fact]
    public void ReadsTheBowlOfTheRealFeedingClips()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(5, clips.BowlXOf(ClipNames.BowlLands, 0));
        Assert.Equal(-28, clips.BowlYOf(ClipNames.BowlLands, 0));
        Assert.Equal(5, clips.BowlXOf(ClipNames.LickBowl, 6));
        Assert.Equal(-5, clips.BowlXOf(ClipNames.LickBowl, 11));
        Assert.Equal(-2, clips.MoveOf(ClipNames.LickBowl, 11));
        Assert.Equal(-38, clips.BowlXOf(ClipNames.PushEnd, 5));
        Assert.Null(clips.BowlXOf(ClipNames.PushEnd, 6));
        Assert.Equal(0, clips.BiteFrameOf(ClipNames.EatLoop));
        Assert.Null(clips.BiteFrameOf(ClipNames.LickBowl));
        Assert.Null(clips.BowlXOf(ClipNames.IdleLoop, 0));
        Assert.Equal(0, clips.BowlYOf(ClipNames.IdleLoop, 0));
        Assert.Equal(16, clips.DistanceOf(ClipNames.PushLoop));
        Assert.Equal(6, clips.FramesOf(ClipNames.EatLoop));
    }

    [Fact]
    public void HasThePictureOfHisEmptyBowlOnEveryFrameHeHasIt()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));
        string[] withBowl = [ClipNames.BowlWalkStart, ClipNames.BowlWalkLoop, ClipNames.BowlWalkStop, ClipNames.BowlPutDown, ClipNames.BowlAskLook, ClipNames.BowlAskPaw, ClipNames.BowlPickUp, ClipNames.BowlFill];
        string[] without = [ClipNames.BowlHungry, ClipNames.BowlLands, ClipNames.EatLoop, ClipNames.IdleLoop];

        Assert.All(withBowl, clip => Assert.All(Enumerable.Range(0, clips.FramesOf(clip)), frame =>
        {
            Assert.InRange(clips.BowlPictureOf(clip, frame) ?? -1, 0, 81);
            Assert.NotNull(clips.BowlXOf(clip, frame));
        }));
        Assert.All(without, clip => Assert.Null(clips.BowlPictureOf(clip, 0)));
    }

    [Fact]
    public void WalksAsFarWithTheBowlAsWithoutIt()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(clips.DistanceOf(ClipNames.StartWalk), clips.DistanceOf(ClipNames.BowlWalkStart));
        Assert.Equal(clips.DistanceOf(ClipNames.WalkLoop), clips.DistanceOf(ClipNames.BowlWalkLoop));
        Assert.Equal(clips.DistanceOf(ClipNames.StopWalk), clips.DistanceOf(ClipNames.BowlWalkStop));
    }

    [Fact]
    public void KeepsTheBowlInFrontOfHisNoseWhileHePushes()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        double?[] bowl = [.. Enumerable.Range(0, clips.FramesOf(ClipNames.PushLoop)).Select(frame => clips.BowlXOf(ClipNames.PushLoop, frame))];

        Assert.All(bowl, x => Assert.Equal(-7, x));
    }

    [Fact]
    public void ReadsTheRealBarkHappyAndJumpClips()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(3, clips.FramesOf(ClipNames.BarkStart));
        Assert.Equal(8, clips.FramesOf(ClipNames.BarkLoop));
        Assert.Equal(4, clips.FramesOf(ClipNames.BarkEnd));
        Assert.Equal(TimeSpan.FromMilliseconds(125), clips.FrameDurationOf(ClipNames.BarkLoop));
        string[] happy = [ClipNames.HappyTurn, ClipNames.HappyBark, ClipNames.HappySpin, ClipNames.HappySpinBark, ClipNames.HappySpinHop, ClipNames.HappyBow, ClipNames.HappyFeet];
        foreach (string name in happy)
        {
            Assert.True(clips.FramesOf(name) > 0, name);
            Assert.Equal(TimeSpan.FromMilliseconds(name is ClipNames.HappyBark or ClipNames.HappyBow ? 62.5 : 31.25), clips.FrameDurationOf(name));
            Assert.Equal(0, clips.DistanceOf(name));
        }

        Assert.Equal(28, clips.FramesOf(ClipNames.JumpForward));
        Assert.Equal(60, clips.DistanceOf(ClipNames.JumpForward));
        Assert.Equal(0, clips.MoveOf(ClipNames.JumpForward, 7));
        Assert.Equal(6, clips.MoveOf(ClipNames.JumpForward, 8));
        Assert.Equal(0, clips.MoveOf(ClipNames.JumpForward, 18));
    }

    [Fact]
    public void ReadsTheRealRunAndBallClips()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(16, clips.FramesOf(ClipNames.RunLoop));
        Assert.Equal(112, clips.DistanceOf(ClipNames.RunLoop));
        Assert.Equal(36, clips.FramesOf(ClipNames.CatchHigh));
        Assert.Equal(12, clips.FramesOf(ClipNames.CarryLoop));
        Assert.Equal(36, clips.DistanceOf(ClipNames.CarryLoop));
        Assert.Equal(9, clips.DistanceOf(ClipNames.CarryStart));
        Assert.Equal(9, clips.DistanceOf(ClipNames.CarryStop));
        Assert.Equal(TimeSpan.FromMilliseconds(31.25), clips.FrameDurationOf(ClipNames.CarryLoop));
        Assert.Equal(24, clips.FramesOf(ClipNames.OfferWaitLoop));
        Assert.Equal(TimeSpan.FromMilliseconds(125), clips.FrameDurationOf(ClipNames.OfferWaitLoop));
        string[] onTheSpot = [ClipNames.BallHoldLoop, ClipNames.BallDrop, ClipNames.OfferStart, ClipNames.OfferLoop, ClipNames.OfferEnd, ClipNames.OfferWaitLoop, ClipNames.OfferUpStart, ClipNames.OfferUpLoop, ClipNames.OfferUpWaitLoop, ClipNames.OfferUpEnd, ClipNames.BallGive, ClipNames.BallGiveUp];
        foreach (string name in onTheSpot)
        {
            Assert.Equal(0, clips.DistanceOf(name));
        }
    }

    [Fact]
    public void ReadsTheRealPettingClips()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(10, clips.FramesOf(ClipNames.PetStart));
        Assert.Equal(24, clips.FramesOf(ClipNames.PetLoop));
        Assert.Equal(10, clips.FramesOf(ClipNames.PetEnd));
        Assert.Equal(8, clips.FramesOf(ClipNames.PetCursorStart));
        Assert.Equal(24, clips.FramesOf(ClipNames.PetCursorLoop));
        Assert.Equal(10, clips.FramesOf(ClipNames.PetCursorEnd));
        Assert.Equal(10, clips.FramesOf(ClipNames.PatStart));
        Assert.Equal(24, clips.FramesOf(ClipNames.PatLoop));
        Assert.Equal(10, clips.FramesOf(ClipNames.PatEnd));
        Assert.Equal(24, clips.FramesOf(ClipNames.BellyStart));
        Assert.Equal(24, clips.FramesOf(ClipNames.BellyLoop));
        Assert.Equal(18, clips.FramesOf(ClipNames.BellyEnd));
        string[] petting =
        [
            ClipNames.PetStart, ClipNames.PetLoop, ClipNames.PetEnd, ClipNames.PetCursorStart, ClipNames.PetCursorLoop, ClipNames.PetCursorEnd,
            ClipNames.PatStart, ClipNames.PatLoop, ClipNames.PatEnd, ClipNames.BellyStart, ClipNames.BellyLoop, ClipNames.BellyEnd,
        ];
        foreach (string name in petting)
        {
            Assert.Equal(TimeSpan.FromMilliseconds(62.5), clips.FrameDurationOf(name));
            Assert.Equal(0, clips.DistanceOf(name));
        }
    }

    [Fact]
    public void ReadsTheRealWaitingForTheThrowClips()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(2, clips.FramesOf(ClipNames.WaitFeetStart));
        Assert.Equal(16, clips.FramesOf(ClipNames.WaitFeetLoop));
        Assert.Equal(4, clips.FramesOf(ClipNames.WaitFeetEnd));
        Assert.Equal(8, clips.FramesOf(ClipNames.WaitBowStart));
        Assert.Equal(24, clips.FramesOf(ClipNames.WaitBowLoop));
        Assert.Equal(10, clips.FramesOf(ClipNames.WaitBowEnd));
        string[] waiting = [ClipNames.WaitFeetStart, ClipNames.WaitFeetLoop, ClipNames.WaitFeetEnd, ClipNames.WaitBowStart, ClipNames.WaitBowLoop, ClipNames.WaitBowEnd];
        foreach (string name in waiting)
        {
            Assert.Equal(TimeSpan.FromMilliseconds(name is ClipNames.WaitBowStart or ClipNames.WaitBowEnd ? 31.25 : 62.5), clips.FrameDurationOf(name));
            Assert.Equal(0, clips.DistanceOf(name));
        }
    }

    [Fact]
    public void ReadsTheRealSleepClips()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(72, clips.FramesOf(ClipNames.LieDown));
        Assert.Equal(24, clips.FramesOf(ClipNames.RestLoop));
        Assert.Equal(16, clips.FramesOf(ClipNames.DozeOff));
        Assert.Equal(24, clips.FramesOf(ClipNames.SleepLoop));
        Assert.Equal(24, clips.FramesOf(ClipNames.SleepLoopZzz));
        Assert.Equal(24, clips.FramesOf(ClipNames.SleepDream));
        Assert.Equal(24, clips.FramesOf(ClipNames.SleepDreamZzz));
        Assert.Equal(31, clips.FramesOf(ClipNames.WakeUp));
        Assert.Equal(6, clips.FramesOf(ClipNames.GetUp));
        foreach (string name in new[] { ClipNames.RestLoop, ClipNames.DozeOff, ClipNames.SleepLoop, ClipNames.SleepLoopZzz })
        {
            Assert.Equal(TimeSpan.FromMilliseconds(125), clips.FrameDurationOf(name));
        }

        foreach (string name in new[] { ClipNames.LieDown, ClipNames.SleepDream, ClipNames.SleepDreamZzz, ClipNames.WakeUp, ClipNames.GetUp })
        {
            Assert.Equal(TimeSpan.FromMilliseconds(62.5), clips.FrameDurationOf(name));
        }

        string[] sleeping = [ClipNames.LieDown, ClipNames.RestLoop, ClipNames.DozeOff, ClipNames.SleepLoop, ClipNames.SleepLoopZzz, ClipNames.SleepDream, ClipNames.SleepDreamZzz, ClipNames.WakeUp, ClipNames.GetUp];
        foreach (string name in sleeping)
        {
            Assert.Equal(0, clips.DistanceOf(name));
        }
    }

    [Fact]
    public void HasABallPointForEveryFrameOfTheRealBallClips()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(RealFile));
        JsonElement root = document.RootElement;
        JsonElement all = root.GetProperty("clips");

        Assert.Equal("props/ball_tennis.png", root.GetProperty("ball").GetProperty("file").GetString());
        string[] withBall = [ClipNames.CatchHigh, ClipNames.CatchMid, ClipNames.CatchLow, ClipNames.BallHoldLoop, ClipNames.BallDrop, ClipNames.CarryStart, ClipNames.CarryLoop, ClipNames.CarryStop, ClipNames.OfferStart, ClipNames.OfferLoop, ClipNames.OfferEnd, ClipNames.OfferWaitLoop, ClipNames.OfferUpStart, ClipNames.OfferUpLoop, ClipNames.OfferUpWaitLoop, ClipNames.OfferUpEnd, ClipNames.BallGive, ClipNames.BallGiveUp];
        foreach (string name in withBall)
        {
            JsonElement clip = all.GetProperty(name);
            int frames = clip.GetProperty("frames").GetInt32();
            Assert.Equal(frames, clip.GetProperty("ballX").GetArrayLength());
            Assert.Equal(frames, clip.GetProperty("ballY").GetArrayLength());
        }

        foreach (string name in new[] { ClipNames.CatchHigh, ClipNames.CatchMid, ClipNames.CatchLow })
        {
            JsonElement clip = all.GetProperty(name);
            int caught = clip.GetProperty("catchFrame").GetInt32();
            Assert.Equal(JsonValueKind.Null, clip.GetProperty("ballX")[caught - 1].ValueKind);
            Assert.Equal(JsonValueKind.Number, clip.GetProperty("ballX")[caught].ValueKind);
        }

        foreach (string name in new[] { ClipNames.BallGive, ClipNames.BallGiveUp })
        {
            JsonElement ballX = all.GetProperty(name).GetProperty("ballX");
            Assert.Equal(JsonValueKind.Number, ballX[0].ValueKind);
            Assert.Equal(JsonValueKind.Null, ballX[1].ValueKind);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.13, 1)]
    [InlineData(0.49, 3)]
    [InlineData(0.51, 0)]
    public void KnowsTheFrameOfALoopAtAnyMoment(double seconds, int frame)
    {
        ClipCatalog clips = new(new Dictionary<string, ClipInfo> { [ClipNames.IdleLoop] = new(4) });

        Assert.Equal(frame, clips.FrameAt(ClipNames.IdleLoop, seconds));
    }

    [Fact]
    public void HasTheBowlTopRowOfTheRealFile()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(RealFile));

        Assert.Equal(SpriteFacts.BowlTopRow, document.RootElement.GetProperty("bowl").GetProperty("top").GetInt32());
    }

    [Fact]
    public void StandsOnTheSameRowAsTheRealFile()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(RealFile));

        Assert.Equal(SpriteFacts.StandingBottomRow, document.RootElement.GetProperty("groundY").GetInt32() + 1);
    }

    [Fact]
    public void PlaysAtTheSameFpsAsTheRealFile()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(RealFile));

        Assert.Equal(SpriteFacts.Fps, document.RootElement.GetProperty("fps").GetDouble());
    }
}
