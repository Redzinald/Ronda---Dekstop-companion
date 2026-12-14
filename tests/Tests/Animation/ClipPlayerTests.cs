using Core.Animation;
using Core.Settings;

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
    });

    private static readonly TimeSpan Never = TimeSpan.FromHours(1);

    private static readonly RondaSettings Calm = new()
    {
        BlinkEveryMin = Never,
        BlinkEveryMax = Never,
        FidgetEveryMin = Never,
        FidgetEveryMax = Never,
        DraggedBlinkEverySwingsMin = 1000,
        DraggedBlinkEverySwingsMax = 1000,
    };

    private static ClipPlayer Player(RondaSettings settings)
    {
        return new ClipPlayer(Clips, settings, new Random(1));
    }

    private static void Tick(ClipPlayer player, int times)
    {
        for (int i = 0; i < times; i++)
        {
            player.Tick();
        }
    }

    [Fact]
    public void StartsOnTheFirstFrameOfIdle()
    {
        ClipPlayer player = Player(Calm);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void AdvancesOneFramePerTick()
    {
        ClipPlayer player = Player(Calm);

        Tick(player, 3);

        Assert.Equal(3, player.CurrentFrame);
    }

    [Fact]
    public void TellsWhenEachFrameStarts()
    {
        ClipPlayer player = Player(Calm);
        List<(string Clip, int Frame)> started = [];
        player.FrameStarted += (clip, frame) => started.Add((clip, frame));

        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);
        Tick(player, 2);

        (string Clip, int Frame)[] expected = [(ClipNames.PickUp, 0), (ClipNames.PickUp, 1), (ClipNames.DraggedLoop, 0)];
        Assert.Equal(expected, started);
    }

    [Fact]
    public void LoopsIdleWhenNothingIsDue()
    {
        ClipPlayer player = Player(Calm);

        Tick(player, 4);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void BlinksInPlaceOfOneIdleCycle()
    {
        ClipPlayer player = Player(Calm with { BlinkEveryMin = TimeSpan.FromSeconds(1), BlinkEveryMax = TimeSpan.FromSeconds(1) });

        Tick(player, 8);
        Assert.Equal(ClipNames.IdleBlink, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);

        Tick(player, 4);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void WaitsForTheEndOfTheCycleBeforeBlinking()
    {
        ClipPlayer player = Player(Calm with { BlinkEveryMin = TimeSpan.FromMilliseconds(1250), BlinkEveryMax = TimeSpan.FromMilliseconds(1250) });

        Tick(player, 10);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(2, player.CurrentFrame);

        Tick(player, 2);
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

        Tick(player, 8);
        Assert.Equal("yawn", player.CurrentClip);

        Tick(player, 2);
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

        for (int i = 0; i < 200; i++)
        {
            player.Tick();
            Assert.NotEqual("yawn", player.CurrentClip);
        }
    }

    [Fact]
    public void PlaysAClipStraightAway()
    {
        ClipPlayer player = Player(Calm);
        Tick(player, 2);

        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);

        Assert.Equal(ClipNames.PickUp, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void GoesOnToTheLoopWhenTheClipEnds()
    {
        ClipPlayer player = Player(Calm);
        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);

        Tick(player, 2);

        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void KeepsSwingingWithoutIdleBlinksOrFidgets()
    {
        ClipPlayer player = Player(Calm with { BlinkEveryMin = TimeSpan.FromMilliseconds(125), BlinkEveryMax = TimeSpan.FromMilliseconds(125) });
        player.Play(ClipNames.DraggedLoop, ClipNames.DraggedLoop);

        Tick(player, 30);

        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);
    }

    [Fact]
    public void BlinksWhileHangingEveryFewSwings()
    {
        ClipPlayer player = Player(Calm with { DraggedBlinkEverySwingsMin = 2, DraggedBlinkEverySwingsMax = 2 });
        player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);

        Tick(player, 2 + 3);
        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);

        Tick(player, 3);
        Assert.Equal(ClipNames.DraggedBlink, player.CurrentClip);

        Tick(player, 3);
        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);
    }

    [Fact]
    public void LandsThenStandsIdle()
    {
        ClipPlayer player = Player(Calm);
        player.Play(ClipNames.Land, ClipNames.IdleLoop);

        Tick(player, 3);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }
}
