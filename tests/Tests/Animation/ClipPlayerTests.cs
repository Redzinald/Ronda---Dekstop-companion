using Core.Animation;
using Core.Settings;

using Tests.Settings;

namespace Tests.Animation;

public class ClipPlayerTests
{
    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(4),
        [ClipNames.IdleBlink] = new(4),
        ["yawn"] = new(2),
        ["sniff"] = new(2),
        [ClipNames.PickUp] = new(2),
        [ClipNames.DraggedLoop] = new(3),
        [ClipNames.DraggedBlink] = new(3),
        [ClipNames.Land] = new(3),
        [ClipNames.StartWalk] = new(2),
        [ClipNames.StopWalk] = new(2),
        [ClipNames.WalkLoop] = new(4, Fps: 16),
        [ClipNames.RunLoop] = new(4, Fps: 32),
        [ClipNames.LookTurn] = new(2),
        [ClipNames.LookLoop] = new(4),
        [ClipNames.LookBlink] = new(4),
    });

    private static readonly RondaSettings Calm = CalmSettings.NoBlinksOrFidgets with
    {
        DraggedBlinkEverySwingsMin = 1000,
        DraggedBlinkEverySwingsMax = 1000,
    };

    private static ClipPlayer Player(RondaSettings settings)
    {
        return new ClipPlayer(Clips, settings, new Random(1));
    }

    private static void Frames(ClipPlayer player, int count)
    {
        for (int started = 0; started < count;)
        {
            if (player.Tick())
            {
                started++;
            }
        }
    }

    [Fact]
    public void StartsOnTheFirstFrameOfIdle()
    {
        ClipPlayer player = Player(Calm);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Theory]
    [InlineData(ClipNames.LookLoop, 4)]
    [InlineData(ClipNames.WalkLoop, 2)]
    [InlineData(ClipNames.RunLoop, 1)]
    public void HoldsAFrameForAsManyTicksAsItsSpeedAsks(string clip, int ticks)
    {
        ClipPlayer player = Player(Calm);
        player.Play(clip, clip);

        for (int frame = 1; frame <= 3; frame++)
        {
            Assert.All(Enumerable.Range(1, ticks - 1), _ => Assert.False(player.Tick()));
            Assert.True(player.Tick());
            Assert.Equal(frame, player.CurrentFrame);
        }
    }

    [Fact]
    public void SwapsTheLoopInTheMiddleOfAFrame()
    {
        ClipPlayer player = Player(Calm);
        player.Play(ClipNames.LookLoop, ClipNames.LookLoop);
        Frames(player, 2);
        Assert.False(player.Tick());
        int started = 0;
        player.FrameStarted += (_, _) => started++;

        player.SwapLoop(ClipNames.LookBlink);
        Assert.Equal((ClipNames.LookBlink, 2), (player.CurrentClip, player.CurrentFrame));
        Assert.Equal(0, started);

        Assert.False(player.Tick());
        Assert.False(player.Tick());
        Assert.True(player.Tick());
        Assert.Equal((ClipNames.LookBlink, 3), (player.CurrentClip, player.CurrentFrame));
        Frames(player, 1);
        Assert.Equal((ClipNames.LookBlink, 0), (player.CurrentClip, player.CurrentFrame));
    }

    [Fact]
    public void PlaysEachQueuedClipAtItsOwnSpeed()
    {
        ClipPlayer player = Player(Calm);
        player.PlayNext([ClipNames.WalkLoop, ClipNames.StopWalk]);
        Frames(player, 4);
        Assert.Equal(ClipNames.WalkLoop, player.CurrentClip);

        bool[] newFrames = [.. Enumerable.Range(0, 16).Select(_ => player.Tick())];

        bool[] expected = [false, true, false, true, false, true, false, true, false, false, false, true, false, false, false, true];
        Assert.Equal(expected, newFrames);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void TellsWhenEachFrameStarts()
    {
        ClipPlayer player = Player(Calm);
        List<(string Clip, int Frame)> started = [];
        player.FrameStarted += (clip, frame) => started.Add((clip, frame));

        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);
        Frames(player, 2);

        (string Clip, int Frame)[] expected = [(ClipNames.PickUp, 0), (ClipNames.PickUp, 1), (ClipNames.DraggedLoop, 0)];
        Assert.Equal(expected, started);
    }

    [Fact]
    public void LoopsIdleWhenNothingIsDue()
    {
        ClipPlayer player = Player(Calm);

        Frames(player, 4);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void BlinksInPlaceOfOneIdleCycle()
    {
        ClipPlayer player = Player(Calm with { BlinkEveryMin = TimeSpan.FromSeconds(1), BlinkEveryMax = TimeSpan.FromSeconds(1) });

        Frames(player, 8);
        Assert.Equal(ClipNames.IdleBlink, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);

        Frames(player, 4);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void WaitsForTheEndOfTheCycleBeforeBlinking()
    {
        ClipPlayer player = Player(Calm with { BlinkEveryMin = TimeSpan.FromMilliseconds(1250), BlinkEveryMax = TimeSpan.FromMilliseconds(1250) });

        Frames(player, 10);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(2, player.CurrentFrame);

        Frames(player, 2);
        Assert.Equal(ClipNames.IdleBlink, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void PlaysAFidgetWhenDueThenGoesBackToIdle()
    {
        RondaSettings settings = Calm with
        {
            FidgetEveryMin = TimeSpan.FromSeconds(1),
            FidgetEveryMax = TimeSpan.FromSeconds(1),
            FidgetWeights = new Dictionary<string, int> { ["yawn"] = 1 },
        };
        ClipPlayer player = Player(settings);

        Frames(player, 8);
        Assert.Equal("yawn", player.CurrentClip);

        Frames(player, 2);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void NeverPicksAFidgetWithZeroWeight()
    {
        RondaSettings settings = Calm with
        {
            FidgetEveryMin = TimeSpan.FromMilliseconds(500),
            FidgetEveryMax = TimeSpan.FromMilliseconds(500),
            FidgetWeights = new Dictionary<string, int> { ["yawn"] = 0, ["sniff"] = 1 },
        };
        ClipPlayer player = Player(settings);

        for (int i = 0; i < 400; i++)
        {
            player.Tick();
            Assert.NotEqual("yawn", player.CurrentClip);
        }
    }

    [Fact]
    public void PlaysAClipStraightAway()
    {
        ClipPlayer player = Player(Calm);
        Frames(player, 2);

        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);

        Assert.Equal(ClipNames.PickUp, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void TellsWhenAClipIsReplacedButNotWhenItEnds()
    {
        ClipPlayer player = Player(Calm);
        int replaced = 0;
        player.ClipReplaced += () => replaced++;

        Frames(player, 6);
        Assert.Equal(0, replaced);

        player.Play(ClipNames.Land, ClipNames.IdleLoop);
        Assert.Equal(1, replaced);
    }

    [Fact]
    public void EndsAClipEarlyAfterTheFirstChosenFrameItReaches()
    {
        ClipPlayer player = Player(Calm);
        player.Play(ClipNames.WalkLoop, ClipNames.WalkLoop);
        player.ReplaceNext([ClipNames.StopWalk]);
        Frames(player, 1);

        player.EndAfterAnyOf(new HashSet<int> { 0, 2 });
        Frames(player, 1);
        Assert.Equal(ClipNames.WalkLoop, player.CurrentClip);
        Assert.Equal(2, player.CurrentFrame);

        Frames(player, 1);
        Assert.Equal(ClipNames.StopWalk, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void EndsOnlyTheClipItIsOnEarly()
    {
        ClipPlayer player = Player(Calm);
        player.Play(ClipNames.WalkLoop, ClipNames.WalkLoop);
        player.ReplaceNext([ClipNames.WalkLoop]);
        Frames(player, 3);

        player.EndAfterAnyOf(new HashSet<int> { 1 });
        Frames(player, 1);
        Assert.Equal(ClipNames.WalkLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);

        Frames(player, 2);
        Assert.Equal(ClipNames.WalkLoop, player.CurrentClip);
        Assert.Equal(2, player.CurrentFrame);
    }

    [Fact]
    public void ReplacesWhatComesNextAndTheLoopAfterIt()
    {
        ClipPlayer player = Player(Calm);
        player.PlayNext([ClipNames.StartWalk]);
        Frames(player, 2);

        player.ReplaceNext([ClipNames.LookTurn], ClipNames.LookLoop);
        Frames(player, 2);
        Assert.Equal(ClipNames.LookTurn, player.CurrentClip);

        Frames(player, 2);
        Assert.Equal(ClipNames.LookLoop, player.CurrentClip);

        Frames(player, 4);
        Assert.Equal(ClipNames.LookLoop, player.CurrentClip);
    }

    [Fact]
    public void DoesNotFidgetWhileLookingAtYou()
    {
        RondaSettings settings = Calm with
        {
            FidgetEveryMin = TimeSpan.FromMilliseconds(500),
            FidgetEveryMax = TimeSpan.FromMilliseconds(500),
            FidgetWeights = new Dictionary<string, int> { ["yawn"] = 1 },
        };
        ClipPlayer player = Player(settings);
        player.Play(ClipNames.LookTurn, ClipNames.LookLoop);

        for (int i = 0; i < 400; i++)
        {
            player.Tick();
            Assert.NotEqual("yawn", player.CurrentClip);
        }
    }

    [Fact]
    public void PlaysTheNextClipsInOrderOnceTheCycleEnds()
    {
        ClipPlayer player = Player(Calm);
        Frames(player, 2);

        player.PlayNext([ClipNames.StartWalk, ClipNames.StopWalk]);
        Frames(player, 1);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);

        Frames(player, 1);
        Assert.Equal(ClipNames.StartWalk, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);

        Frames(player, 2);
        Assert.Equal(ClipNames.StopWalk, player.CurrentClip);

        Frames(player, 2);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void DoesNotCountDownToAFidgetWhileOtherClipsAreQueued()
    {
        RondaSettings settings = Calm with
        {
            FidgetEveryMin = TimeSpan.FromSeconds(1),
            FidgetEveryMax = TimeSpan.FromSeconds(1),
            FidgetWeights = new Dictionary<string, int> { ["yawn"] = 1 },
        };
        ClipPlayer player = Player(settings);
        player.PlayNext(Enumerable.Repeat(ClipNames.StartWalk, 20));

        Frames(player, 4 + 40);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void ForgetsTheNextClipsWhenAnotherClipIsPlayed()
    {
        ClipPlayer player = Player(Calm);
        player.PlayNext([ClipNames.StartWalk, ClipNames.StopWalk]);

        player.Play(ClipNames.Land, ClipNames.IdleLoop);
        Frames(player, 3);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void GoesOnToTheLoopWhenTheClipEnds()
    {
        ClipPlayer player = Player(Calm);
        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);

        Frames(player, 2);

        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void KeepsSwingingWithoutIdleBlinksOrFidgets()
    {
        ClipPlayer player = Player(Calm with { BlinkEveryMin = TimeSpan.FromMilliseconds(125), BlinkEveryMax = TimeSpan.FromMilliseconds(125) });
        player.Play(ClipNames.DraggedLoop, ClipNames.DraggedLoop);

        Frames(player, 30);

        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);
    }

    [Fact]
    public void BlinksWhileHangingEveryFewSwings()
    {
        ClipPlayer player = Player(Calm with { DraggedBlinkEverySwingsMin = 2, DraggedBlinkEverySwingsMax = 2 });
        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);

        Frames(player, 2 + 3);
        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);

        Frames(player, 3);
        Assert.Equal(ClipNames.DraggedBlink, player.CurrentClip);

        Frames(player, 3);
        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);
    }

    [Fact]
    public void LandsThenStandsIdle()
    {
        ClipPlayer player = Player(Calm);
        player.Play(ClipNames.Land, ClipNames.IdleLoop);

        Frames(player, 3);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void DoesHappyFidgetsOnlyWhileHeIsHappyAndNotSleepy(bool isHappy, bool isSleepy, bool expected)
    {
        ClipPlayer player = Player(Calm with
        {
            FidgetEveryMin = TimeSpan.FromSeconds(1),
            FidgetEveryMax = TimeSpan.FromSeconds(1),
            FidgetWeights = new Dictionary<string, int> { ["sniff"] = 1 },
            HappyFidgetWeights = new Dictionary<string, int> { [ClipNames.LookTurn] = 3 },
        });
        bool didAHappyOne = false;
        player.FrameStarted += (clip, _) => didAHappyOne |= clip == ClipNames.LookTurn;
        player.IsHappy = isHappy;
        player.IsSleepy = isSleepy;

        Frames(player, 200);

        Assert.Equal(expected, didAHappyOne);
    }

    [Fact]
    public void EverySecondFidgetIsAYawnWhileHeIsSleepy()
    {
        RondaSettings settings = Calm with
        {
            FidgetEveryMin = TimeSpan.FromSeconds(1),
            FidgetEveryMax = TimeSpan.FromSeconds(1),
            FidgetWeights = new Dictionary<string, int> { ["sniff"] = 1, ["yawn"] = 5 },
        };
        ClipPlayer player = Player(settings);
        List<string> fidgets = [];
        player.FrameStarted += (clip, frame) =>
        {
            if (frame == 0 && (clip is "sniff" or "yawn"))
            {
                fidgets.Add(clip);
            }
        };
        player.IsSleepy = true;

        Frames(player, 100);

        Assert.True(fidgets.Count >= 6);
        Assert.Equal(["sniff", "yawn", "sniff", "yawn", "sniff", "yawn"], fidgets.Take(6));
    }
}
