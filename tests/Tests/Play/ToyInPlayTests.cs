using Core.Pet;
using Core.Play;
using Core.Settings;
using Core.Shop;

using Microsoft.Extensions.Time.Testing;

using Tests.Pet;

using static Tests.Ground.FullHdMonitor;

namespace Tests.Play;

public class ToyInPlayTests
{
    private const double Scale = 2;
    private static readonly Coordinates Start = new(900, 1014);

    private readonly FakeTimeProvider _time = new();
    private readonly Ball _ball;
    private readonly ToyBox _toys;
    private readonly ToyInPlay _toy;

    public ToyInPlayTests()
    {
        RondaSettings settings = new();
        FakePetMemoryStore store = new(new PetMemory { ToysBought = [Toy.RedBall, Toy.TennisBall] });
        _ball = new Ball(_time, settings);
        _toys = new ToyBox(store, new Bones(store), settings);
        _toy = new ToyInPlay(_ball, _toys);
    }

    [Fact]
    public void SwappingWhileABallIsOutCountsFromTheNextThrow()
    {
        _ball.Throw(Start, Facing.Right, WorkArea, Scale);
        _toys.Next();
        Assert.Equal(Toy.RedBall, _toy.Toy);

        _ball.Grab(_ball.Position);
        _ball.Release();
        Assert.Equal(Toy.RedBall, _toy.Toy);

        _ball.Throw(Start, Facing.Right, WorkArea, Scale);
        Assert.Equal(Toy.TennisBall, _toy.Toy);
    }

    [Theory]
    [InlineData(Toy.Rope)]
    [InlineData(Toy.Duck)]
    public void ABallNeverLooksLikeAnotherToy(Toy picked)
    {
        FakePetMemoryStore store = new(new PetMemory { ToysBought = [Toy.TennisBall, picked], Toy = picked });
        ToyBox toys = new(store, new Bones(store), new RondaSettings());
        ToyInPlay toy = new(_ball, toys);
        Assert.Equal(picked, toys.Picked);
        Assert.Equal(Toy.TennisBall, toy.Toy);

        _ball.Throw(Start, Facing.Right, WorkArea, Scale);
        Assert.Equal(Toy.TennisBall, toy.Toy);
    }

    [Fact]
    public void OnlyTheTennisBallTurns()
    {
        Assert.Equal([0], PicturesOfAThrow());

        _toys.Next();

        Assert.Equal(8, PicturesOfAThrow().Count);
    }

    private HashSet<int> PicturesOfAThrow()
    {
        HashSet<int> pictures = [];
        _ball.Throw(Start, Facing.Right, WorkArea, Scale);
        while (_ball.IsMoving)
        {
            _time.Advance(TimeSpan.FromMilliseconds(1));
            _ = _ball.Step([WorkArea]);
            _ = pictures.Add(_toy.Picture);
        }

        return pictures;
    }
}
