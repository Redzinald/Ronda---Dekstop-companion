using Core.Animation;
using Core.Pet;
using Core.Petting;

namespace Tests.Petting;

public class StrokingTests
{
    private static readonly PetKind[] MenuKinds = [PetKind.Strokes, PetKind.Pats, PetKind.Belly];

    private static Dictionary<PetKind, int> Only(params PetKind[] kinds)
    {
        return kinds.ToDictionary(kind => kind, _ => 1);
    }

    private static List<string> Expected(PetKind kind, int loops)
    {
        PetClips clips = PetClips.Of(kind);
        return [clips.Start, .. Enumerable.Repeat(clips.Loop, loops), clips.End];
    }

    [Theory]
    [InlineData(PetKind.Strokes)]
    [InlineData(PetKind.Pats)]
    [InlineData(PetKind.Belly)]
    public void PlaysTheKindsStartThenThreeLoopsThenItsEnd(PetKind kind)
    {
        PettingScene scene = new(Only(kind));

        scene.RequestAndStep();
        Assert.Equal(PetState.BeingPetted, scene.Pet.State);
        scene.RunUntil(() => scene.Pet.State == PetState.Idle);

        Assert.Equal(Expected(kind, 3), scene.PettingClips);
    }

    [Fact]
    public void StartsWhenTheIdleCycleEnds()
    {
        PettingScene scene = new(Only(PetKind.Pats));

        scene.RequestAndStep();
        scene.RunUntil(() => scene.Player.CurrentClip != ClipNames.IdleLoop);

        Assert.Equal(ClipNames.PatStart, scene.Player.CurrentClip);
        Assert.Equal(Tests.Play.FetchScene.Clips.FrameDurationOf(ClipNames.IdleLoop) * Tests.Play.FetchScene.Clips.FramesOf(ClipNames.IdleLoop), scene.Elapsed);
    }

    [Fact]
    public void PicksTheKindAtRandomEachTime()
    {
        HashSet<string> firstClips = [];
        for (int seed = 0; seed < 30; seed++)
        {
            PettingScene scene = new(seed: seed);
            scene.RequestAndStep();
            scene.RunUntil(() => scene.PettingClips.Any());
            firstClips.Add(scene.PettingClips.First());
        }

        Assert.Equal([ClipNames.BellyStart, ClipNames.PatStart, ClipNames.PetStart], firstClips.Order());
    }

    [Fact]
    public void StandsIdleAgainAsTheLastFrameOfTheEndStarts()
    {
        PettingScene scene = new(Only(PetKind.Belly));

        scene.RequestAndStep();
        scene.RunUntil(() => scene.Pet.State == PetState.Idle);

        List<(string Clip, int Frame, PetState State)> end = [.. scene.Frames.Where(each => each.Clip == ClipNames.BellyEnd)];
        Assert.Equal(18, end.Count);
        Assert.All(end.Take(17), each => Assert.Equal(PetState.BeingPetted, each.State));
        Assert.Equal(PetState.Idle, end[^1].State);
    }

    [Theory]
    [InlineData(ClipNames.LookTurn)]
    [InlineData(ClipNames.LookLoop)]
    [InlineData(ClipNames.LookBlink)]
    public void TurnsBackFromYouFirst(string looking)
    {
        PettingScene scene = new(Only(PetKind.Strokes));
        scene.Player.Play(looking, ClipNames.LookLoop);

        scene.RequestAndStep();
        scene.RunUntil(() => scene.Pet.State == PetState.Idle);

        Assert.Equal([looking, ClipNames.LookBack, ClipNames.PetStart], scene.Started.Take(3));
    }

    [Fact]
    public void WaitsUntilHeIsIdle()
    {
        PettingScene scene = new();
        scene.Pet.Handle(PetEvent.WanderDue);

        scene.RequestAndStep();
        Assert.Equal(PetState.Walk, scene.Pet.State);

        scene.Pet.Handle(PetEvent.Arrived);
        scene.Stroking.Step();

        Assert.Equal(PetState.BeingPetted, scene.Pet.State);
    }

    [Fact]
    public void ForgetsTheRequestWhenHeIsGrabbed()
    {
        PettingScene scene = new();
        scene.Pet.Handle(PetEvent.WanderDue);
        scene.RequestAndStep();

        scene.Pet.Handle(PetEvent.DragStarted);
        scene.Pet.Handle(PetEvent.Dropped);
        scene.Pet.Handle(PetEvent.Landed);
        scene.Stroking.Step();

        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Theory]
    [InlineData(PetEvent.DragStarted)]
    [InlineData(PetEvent.DragStarted, PetEvent.Dropped)]
    public void IgnoresTheButtonWhileHeIsHeldOrFalling(params PetEvent[] before)
    {
        PettingScene scene = new();
        foreach (PetEvent petEvent in before)
        {
            scene.Pet.Handle(petEvent);
        }

        scene.Stroking.Request();
        scene.Pet.Handle(PetEvent.Dropped);
        scene.Pet.Handle(PetEvent.Landed);
        scene.Stroking.Step();

        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void AGrabStopsThePettingAtOnce()
    {
        PettingScene scene = new(Only(PetKind.Belly));
        scene.RequestAndStep();
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.BellyLoop);

        scene.Pet.Handle(PetEvent.DragStarted);
        scene.Player.Play(ClipNames.PickUp, ClipNames.IdleLoop);
        scene.Pet.Handle(PetEvent.Dropped);
        scene.Pet.Handle(PetEvent.Landed);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.IdleLoop);

        Assert.DoesNotContain(ClipNames.BellyEnd, scene.Started);
        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void APressWhileHeIsPettedMakesItLongerWithTheSameKind()
    {
        PettingScene scene = new(Only(PetKind.Pats));
        scene.RequestAndStep();
        scene.RunUntil(() => scene.Started.Count(clip => clip == ClipNames.PatLoop) == 2);

        scene.Stroking.Request();
        scene.RunUntil(() => scene.Pet.State == PetState.Idle);

        Assert.Equal(Expected(PetKind.Pats, 4), scene.PettingClips);
    }

    [Fact]
    public void APressDuringTheEndPetsHimAgainRightAfter()
    {
        PettingScene scene = new(Only(PetKind.Strokes));
        scene.RequestAndStep();
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.PetEnd);

        scene.Stroking.Request();
        scene.RunUntil(() => scene.Player.CurrentClip != ClipNames.PetEnd);

        Assert.Equal(ClipNames.PetStart, scene.Player.CurrentClip);
        Assert.Equal(PetState.BeingPetted, scene.Pet.State);
    }

    [Fact]
    public void PlaysAsManyLoopsAsTheSettingSays()
    {
        PettingScene scene = new(Only(PetKind.Strokes));
        Stroking stroking = new(scene.Pet, scene.Player, Tests.Play.FetchScene.Clips, scene.Fetch, scene.Ball, scene.Time, scene.Settings with { PetLoops = 1 }, new Random(1));

        stroking.Request();
        stroking.Step();
        scene.RunUntil(() => scene.Pet.State == PetState.Idle);

        Assert.Equal(Expected(PetKind.Strokes, 1), scene.PettingClips);
    }

    [Fact]
    public void RollsOnHisBackWhenNothingNeedsHimToMove()
    {
        PettingScene scene = new(Only(PetKind.Belly));

        scene.RequestAndStep();
        scene.RunUntil(() => scene.PettingClips.Any());

        Assert.Equal(ClipNames.BellyStart, scene.PettingClips.First());
    }

    [Theory]
    [InlineData("flying")]
    [InlineData("in your hand")]
    [InlineData("waiting to be fetched")]
    public void LeavesOutTheBellyRubWhileABallNeedsHim(string ball)
    {
        PettingScene scene = new(Only(PetKind.Belly, PetKind.Pats));
        if (ball == "waiting to be fetched")
        {
            scene.Menu.Open();
        }

        scene.ThrowTheBall();
        if (ball == "in your hand")
        {
            scene.LetTheBallComeToRest();
            scene.Ball.Grab(scene.Ball.Center);
        }
        else if (ball == "waiting to be fetched")
        {
            scene.FetchSeesTheThrow();
            scene.LetTheBallComeToRest();
            scene.Menu.Close();
            Assert.True(scene.Fetch.WantsBall);
            Assert.False(scene.Ball.IsMoving);
        }

        scene.RequestAndStep();
        scene.RunUntil(() => scene.PettingClips.Any());

        Assert.Equal(ClipNames.PatStart, scene.PettingClips.First());
    }

    [Fact]
    public void NeverPicksAKindWithNoWeight()
    {
        foreach (PetKind kind in MenuKinds)
        {
            PettingScene scene = new(new Dictionary<PetKind, int> { [kind] = 1, [PetKind.Cursor] = 0 });
            scene.RequestAndStep();
            scene.RunUntil(() => scene.PettingClips.Any());

            Assert.Equal(PetClips.Of(kind).Start, scene.PettingClips.First());
        }
    }
}
