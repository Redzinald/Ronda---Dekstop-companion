using Core.Pet;
using Core.Play;

using Tests.BoneFetch;

namespace Tests.Play;

public class PlayingTests
{
    private readonly BoneScene _scene = new();
    private readonly ToyBox _toys;
    private readonly Playing _playing;

    public PlayingTests()
    {
        _ = _scene.Store.Change(memory => memory with { ToysBought = [Toy.TennisBall, Toy.Rope], Toy = Toy.TennisBall });
        _toys = new ToyBox(_scene.Store, _scene.Bones, _scene.Settings);
        _playing = new Playing(_toys, _scene.BallPlay, _scene.RopeTrip, _scene.DuckTrip, _scene.Pet);
    }

    [Fact]
    public void ThrowsTheBallWhenTheBallIsPicked()
    {
        _playing.Request();

        _scene.RunUntil(() => _scene.Ball.IsOut);

        Assert.False(_scene.RopeTrip.IsOn);
        Assert.False(_scene.Rope.IsOut);
    }

    [Fact]
    public void ThrowsTheRopeOnceYouSwapToIt()
    {
        _toys.Next();
        _playing.Request();

        _scene.RunUntil(() => _scene.Rope.IsOut);

        Assert.Equal(PetState.WithRope, _scene.Pet.State);
        Assert.False(_scene.Ball.IsOut);
    }

    [Fact]
    public void ThrowsTheDuckWhenTheDuckIsPicked()
    {
        _ = _scene.Store.Change(memory => memory with { ToysBought = [Toy.Duck], Toy = Toy.Duck });
        ToyBox toys = new(_scene.Store, _scene.Bones, _scene.Settings);
        Assert.Equal(Toy.Duck, toys.Picked);

        new Playing(toys, _scene.BallPlay, _scene.RopeTrip, _scene.DuckTrip, _scene.Pet).Request();

        _scene.RunUntil(() => _scene.DuckTrip.IsOn);
        Assert.True(_scene.Duck.IsShown);
        Assert.False(_scene.Ball.IsOut);
        Assert.False(_scene.Rope.IsOut);
        Assert.False(_scene.RopeTrip.IsOn);
    }
}
