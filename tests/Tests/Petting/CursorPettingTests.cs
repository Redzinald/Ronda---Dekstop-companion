using Core.Animation;
using Core.Pet;
using Core.Petting;

using Tests.Hiding;

namespace Tests.Petting;

public class CursorPettingTests
{
    private static readonly TimeSpan Swing = TimeSpan.FromSeconds(0.3);

    private readonly PettingScene _scene = new(new Dictionary<PetKind, int> { [PetKind.Strokes] = 1 });

    private static double BackAndForth(TimeSpan t, double from, double to, TimeSpan swing)
    {
        double phase = t / swing % 2;
        return from + ((to - from) * (phase < 1 ? phase : 2 - phase));
    }

    private Coordinates RubHisHead(TimeSpan t)
    {
        return _scene.OnHisFrame(BackAndForth(t, 10, 40, Swing), 30);
    }

    private List<string> CursorClips()
    {
        return [.. _scene.PettingClips];
    }

    [Fact]
    public void RubbingBackAndForthOverHisHeadPetsHim()
    {
        _scene.RunUntil(() => _scene.Pet.State == PetState.BeingPetted, RubHisHead);
        Assert.True(_scene.Elapsed < TimeSpan.FromSeconds(0.5));

        _scene.RunUntil(() => _scene.Pet.State == PetState.Idle);

        Assert.Equal([ClipNames.PetCursorStart, ClipNames.PetCursorLoop, ClipNames.PetCursorEnd], CursorClips());
    }

    [Fact]
    public void KeepsPettingWhileTheRubbingGoesOn()
    {
        _scene.RunUntil(() => _scene.Started.Count(clip => clip == ClipNames.PetCursorLoop) == 3, RubHisHead);

        _scene.RunUntil(() => _scene.Pet.State == PetState.Idle, _ => PettingScene.Away);

        Assert.Equal([ClipNames.PetCursorStart, ClipNames.PetCursorLoop, ClipNames.PetCursorLoop, ClipNames.PetCursorLoop, ClipNames.PetCursorEnd], CursorClips());
    }

    [Fact]
    public void RubbingDuringTheEndDoesNotBringItBack()
    {
        _scene.RunUntil(() => _scene.Pet.State == PetState.BeingPetted, RubHisHead);
        _scene.RunUntil(() => _scene.Player.CurrentClip == ClipNames.PetCursorEnd, _ => PettingScene.Away);

        _scene.RunUntil(() => _scene.Pet.State == PetState.Idle, RubHisHead);

        Assert.Equal([ClipNames.PetCursorStart, ClipNames.PetCursorLoop, ClipNames.PetCursorEnd], CursorClips());
    }

    [Fact]
    public void OneSweepAcrossHisHeadIsNotPetting()
    {
        _scene.Run(TimeSpan.FromSeconds(3), t => _scene.OnHisFrame(Math.Min(46, 6 + (t.TotalSeconds * 60)), 30));

        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    [Fact]
    public void RubbingTooLittleIsNotPetting()
    {
        _scene.Run(TimeSpan.FromSeconds(3), t => _scene.OnHisFrame(BackAndForth(t, 20, 30, TimeSpan.FromSeconds(0.4)), 30));

        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    [Theory]
    [InlineData(70)]
    [InlineData(5)]
    public void RubbingAwayFromHisHeadIsNotPetting(int row)
    {
        _scene.Run(TimeSpan.FromSeconds(3), t => _scene.OnHisFrame(BackAndForth(t, 10, 40, Swing), row));

        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    [Fact]
    public void FollowsHisHeadWhenHeFacesRight()
    {
        _scene.Turning.Face(Facing.Right);

        _scene.Run(TimeSpan.FromSeconds(3), RubHisHead);
        Assert.Equal(PetState.Idle, _scene.Pet.State);

        _scene.RunUntil(() => _scene.Pet.State == PetState.BeingPetted, t => _scene.OnHisFrame(96 - BackAndForth(t, 10, 40, Swing), 30));
    }

    [Fact]
    public void DoesNotPetHimWhileTheMenuIsOpen()
    {
        _scene.Menu.Open();

        _scene.Run(TimeSpan.FromSeconds(3), RubHisHead);

        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    [Fact]
    public void DoesNotPetHimWhileHeIsPressed()
    {
        _scene.GrabAndDrop.Press(_scene.OnHisFrame(20, 30), _scene.Dog, PettingScene.Window);

        _scene.Run(TimeSpan.FromSeconds(3), RubHisHead);

        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    [Fact]
    public void DoesNotPetHimWhileHeIsHidden()
    {
        _scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        _scene.Hiding.Check(_scene.Dog);
        Assert.True(_scene.Hiding.IsHidden);

        _scene.Run(TimeSpan.FromSeconds(3), RubHisHead);

        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    [Fact]
    public void DoesNotPetHimWhileHeIsBusy()
    {
        _scene.Pet.Handle(PetEvent.WanderDue);

        _scene.Run(TimeSpan.FromSeconds(3), RubHisHead);

        Assert.Equal(PetState.Walk, _scene.Pet.State);
    }

    [Fact]
    public void RubbingNeverChangesNorLengthensTheMenusPetting()
    {
        _scene.RequestAndStep();

        _scene.RunUntil(() => _scene.Pet.State == PetState.Idle, RubHisHead);

        Assert.Equal([ClipNames.PetStart, ClipNames.PetLoop, ClipNames.PetLoop, ClipNames.PetLoop, ClipNames.PetEnd], CursorClips().Take(5));
    }

    [Fact]
    public void ThePetButtonWhileHeIsPettedByTheCursorMakesItLonger()
    {
        _scene.RunUntil(() => _scene.Player.CurrentClip == ClipNames.PetCursorStart, RubHisHead);

        _scene.Stroking.Request();
        _scene.RunUntil(() => _scene.Pet.State == PetState.Idle, _ => PettingScene.Away);

        Assert.Equal([ClipNames.PetCursorStart, .. Enumerable.Repeat(ClipNames.PetCursorLoop, 3), ClipNames.PetCursorEnd], CursorClips());
    }

    [Fact]
    public void StartsAgainWithANewRubOnceItIsOver()
    {
        _scene.RunUntil(() => _scene.Pet.State == PetState.BeingPetted, RubHisHead);
        _scene.RunUntil(() => _scene.Pet.State == PetState.Idle, _ => PettingScene.Away);

        _scene.RunUntil(() => _scene.Pet.State == PetState.BeingPetted, RubHisHead);
    }

    [Fact]
    public void WorksInSpritePixelsAtAnyScale()
    {
        CursorRub rub = new(_scene.Time, _scene.Settings);
        DogWindowDimensions threeTimes = new(288, 288);
        Coordinates dog = new(0, 0);

        bool rubbed = false;
        for (int i = 0; i < 40 && !rubbed; i++)
        {
            _scene.Time.Advance(TimeSpan.FromMilliseconds(30));
            double x = BackAndForth(TimeSpan.FromMilliseconds(30 * i), 10, 40, Swing);
            rubbed = rub.Track(new Coordinates((int)(x * 3), 30 * 3), dog, threeTimes, Facing.Left);
        }

        Assert.True(rubbed);
    }
}
