using Core.Animation;
using Core.Clothes;
using Core.Ground;
using Core.NoGravity;
using Core.Pet;
using Core.Play;

using Tests.BoneFetch;
using Tests.Hiding;
using Tests.Play;

namespace Tests.NoGravity;

public class NoGravityTripTests
{
    private static readonly TimeSpan Refresh = TimeSpan.FromMilliseconds(8);

    private readonly BoneScene _scene = new();

    private NoGravityTrip Trip => _scene.NoGravity;

    public NoGravityTripTests()
    {
        Costume astronaut = ClothesCatalog.Costumes.First(costume => costume.Name == CostumeName.Astronaut);
        _scene.Wardrobe.Receive([.. astronaut.Pieces]);
        _scene.Wardrobe.PutOn(astronaut);
        Trip.ArePicturesReady = true;
    }

    [Fact]
    public void NeedsTheWholeCostume()
    {
        _scene.Wardrobe.PutOnOrTakeOff(ClothesPiece.MoonHelmet);

        Trip.Toggle();

        Assert.False(Trip.IsWanted);
    }

    [Fact]
    public void WaitsForHisPictures()
    {
        Trip.ArePicturesReady = false;
        Trip.Toggle();
        _scene.Run(TimeSpan.FromSeconds(1));
        Assert.Equal(PetState.Idle, _scene.Pet.State);

        Trip.ArePicturesReady = true;
        _scene.RunUntil(PetState.NoGravity);
    }

    [Fact]
    public void LiftsOffWhereHeStandsAndThenFloats()
    {
        Coordinates stood = _scene.Position;
        Trip.Toggle();
        _scene.RunUntil(PetState.NoGravity);
        Assert.Equal(stood, Trip.DogPosition);

        Step(TimeSpan.FromSeconds(2.5));

        Assert.Equal(NoGravityStage.Floating, Trip.Stage);
        Assert.True(Trip.DogPosition.Y < stood.Y - 60);
    }

    [Theory]
    [InlineData(PetState.Idle)]
    [InlineData(PetState.Resting)]
    [InlineData(PetState.Snacking)]
    public void ADoubleClickTurnsGravityOffAtOnceWhateverHeIsDoing(PetState doing)
    {
        if (doing != PetState.Idle)
        {
            Action ask = doing == PetState.Resting ? _scene.Resting.Request : _scene.Snacking.Request;
            ask();
            _scene.RunUntil(doing);
        }

        DoubleClickOnTheGround();
        Trip.StartIfDue(_scene.Position, BoneScene.Main, FetchScene.Window);

        Assert.Equal(PetState.NoGravity, _scene.Pet.State);
        Assert.False(_scene.Menu.IsOpen);
        int stood = Trip.DogPosition.Y;
        Step(Refresh * 3);
        Assert.True(Trip.DogPosition.Y < stood);
    }

    [Fact]
    public void ADoubleClickInTheAirTurnsGravityBackOn()
    {
        FloatAround();

        ClickInTheAir();
        Step(TimeSpan.FromMilliseconds(80));
        ClickInTheAir();

        Assert.False(_scene.Menu.IsOpen);
        AssertComesDown();
    }

    [Fact]
    public void OneClickOpensTheMenuOnceNoSecondCame()
    {
        _scene.ClickOnHisBack();
        Assert.False(_scene.Menu.IsOpen);

        _scene.Run(TimeSpan.FromSeconds(0.4));

        Assert.True(_scene.Menu.IsOpen);
        Assert.False(Trip.IsWanted);
    }

    [Fact]
    public void WithoutTheCostumeEveryClickCountsAtOnce()
    {
        _scene.Wardrobe.TakeAllOff();

        _scene.ClickOnHisBack();
        Assert.True(_scene.Menu.IsOpen);
        _scene.ClickOnHisBack();

        Assert.False(_scene.Menu.IsOpen);
        Assert.False(Trip.IsWanted);
    }

    [Fact]
    public void TakingAPieceOffEndsItAndHeLands()
    {
        FloatAround();

        _scene.Wardrobe.PutOnOrTakeOff(ClothesPiece.MoonBoots);

        AssertComesDown();
    }

    [Fact]
    public void AnotherColourEndsIt()
    {
        FloatAround();
        ClothesColour other = ClothesCatalog.Of(ClothesPiece.MoonSuit).Colours.First(colour => colour != ClothesColour.White);

        _scene.Wardrobe.PickColour(ClothesPiece.MoonSuit, other);

        AssertComesDown();
    }

    [Fact]
    public void EndsAlsoUpsideDown()
    {
        FloatAround();
        _scene.Body.Angle = 3;
        _scene.Body.SpeedX = 500;

        Trip.Toggle();

        AssertComesDown();
    }

    [Fact]
    public void AFullscreenAppEndsIt()
    {
        FloatAround();
        _scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        for (int check = 0; check < 5 && !_scene.Hiding.IsHidden; check++)
        {
            _scene.Time.Advance(TimeSpan.FromSeconds(1));
            _scene.Hiding.Check(Trip.Middle);
        }

        Assert.True(_scene.Hiding.IsHidden);
        AssertComesDown();
    }

    [Fact]
    public void AClickOpensTheMenuAndHeKeepsFloating()
    {
        FloatAround();

        ClickInTheAir();
        _scene.Run(TimeSpan.FromSeconds(0.4));

        Assert.True(_scene.Menu.IsOpen);
        Assert.Equal(NoGravityStage.Floating, Trip.Stage);
    }

    [Fact]
    public void ADragHoldsHimAndLettingGoThrowsHimNoFasterThanTheLimit()
    {
        FloatAround();
        Coordinates cursor = Trip.Middle;
        Trip.Press(cursor);
        for (int step = 0; step < 20; step++)
        {
            cursor += new Coordinates(40, 0);
            Step(Refresh, cursor);
        }

        Assert.Equal(NoGravityStage.Held, Trip.Stage);
        Assert.True(_scene.Pet.IsInYourHand);

        _scene.Body.Spin = 0;
        Trip.Release();

        Assert.Equal(NoGravityStage.Floating, Trip.Stage);
        Assert.False(_scene.Pet.IsInYourHand);
        Assert.False(_scene.Menu.IsOpen);
        Assert.Equal(_scene.Settings.NoGravityMaxThrow, _scene.Body.SpeedX, precision: 3);
    }

    [Fact]
    public void StaysOnTheMonitorYouCarryHimTo()
    {
        FloatAround();
        Coordinates cursor = Trip.Middle;
        Trip.Press(cursor);
        Step(Refresh, cursor + new Coordinates(20, 0));
        Coordinates there = new(2600, 500);
        Step(TimeSpan.FromSeconds(1), there, BoneScene.RightMonitor);
        Assert.InRange(Trip.Middle.X, there.X - 100, there.X + 100);

        Trip.Release();
        _scene.Body.SpeedX = -800;
        for (int step = 0; step < 1000; step++)
        {
            Step(Refresh, workArea: BoneScene.RightMonitor);
            Assert.True(Trip.Middle.X > BoneScene.RightMonitor.X);
        }
    }

    [Fact]
    public void NothingElseStartsWhileHeFloats()
    {
        FloatAround();
        _scene.Stroking.Request();
        _scene.Resting.Request();
        _scene.Snacking.Request();

        _scene.Run(TimeSpan.FromMinutes(50), userIsActive: false);

        Assert.Equal(PetState.NoGravity, _scene.Pet.State);
        Assert.False(_scene.Stroking.IsAsked || _scene.Resting.IsAsked || _scene.Snacking.IsAsked);
    }

    [Fact]
    public void ToysStayAwayWhileHeFloats()
    {
        _ = _scene.Store.Change(memory => memory with { ToysBought = [Toy.TennisBall], Toy = Toy.TennisBall });
        Playing playing = new(new ToyBox(_scene.Store, _scene.Bones, _scene.Settings), _scene.BallPlay, _scene.RopeTrip, _scene.DuckTrip, _scene.Pet);
        FloatAround();
        playing.Request();

        Trip.Toggle();
        AssertComesDown();
        _scene.Run(TimeSpan.FromSeconds(10));

        Assert.False(_scene.Ball.IsOut);
    }

    [Fact]
    public void AFullscreenAppDoesNotTakeHimOutOfYourHand()
    {
        FloatAround();
        Trip.Press(Trip.Middle);
        Step(Refresh, Trip.Middle + new Coordinates(20, 0));
        _scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        for (int check = 0; check < 5; check++)
        {
            _scene.Time.Advance(TimeSpan.FromSeconds(1));
            _scene.Hiding.Check(Trip.Middle);
        }

        Assert.False(_scene.Hiding.IsHidden);
        Assert.Equal(NoGravityStage.Held, Trip.Stage);
    }

    private void DoubleClickOnTheGround()
    {
        _scene.ClickOnHisBack();
        _scene.Time.Advance(TimeSpan.FromMilliseconds(120));
        _scene.ClickOnHisBack();
    }

    private void ClickInTheAir()
    {
        Coordinates cursor = Trip.Middle;
        Trip.Press(cursor);
        Step(TimeSpan.FromMilliseconds(80), cursor);
        Trip.Release();
    }

    private void FloatAround()
    {
        Trip.Toggle();
        _scene.RunUntil(PetState.NoGravity);
        Step(TimeSpan.FromSeconds(4));
        Assert.Equal(NoGravityStage.Floating, Trip.Stage);
    }

    private void Step(TimeSpan duration, Coordinates? cursor = null, SpaceWithoutTaskbar? workArea = null)
    {
        for (TimeSpan stepped = TimeSpan.Zero; stepped < duration; stepped += Refresh)
        {
            _scene.Time.Advance(Refresh);
            Trip.Step(cursor, workArea ?? BoneScene.Main, FetchScene.Window);
        }
    }

    private void AssertComesDown()
    {
        Assert.False(Trip.IsWanted);
        Step(TimeSpan.FromSeconds(1.5));
        Assert.False(Trip.IsOn);
        Assert.Equal(PetState.Falling, _scene.Pet.State);
        Assert.Equal(ClipNames.FallLoop, _scene.Player.CurrentClip);

        _scene.Land();

        Assert.Equal(PetState.Idle, _scene.Pet.State);
        Assert.Equal(ClipNames.Land, _scene.Player.CurrentClip);
        Assert.Equal(FetchScene.StandingTop, _scene.Position.Y);
        Assert.InRange(_scene.Position.X, BoneScene.Main.X - 20, BoneScene.Main.Right - BoneScene.Width + 20);
    }
}
