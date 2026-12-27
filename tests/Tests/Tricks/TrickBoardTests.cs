using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Tricks;

namespace Tests.Tricks;

public class TrickBoardTests
{
    [Theory]
    [InlineData(8, TrickOffer.Teach, 0)]
    [InlineData(7, TrickOffer.CantAfford, 1)]
    public void OffersATrickHeCanPayFor(int bones, TrickOffer offer, int missing)
    {
        TrickScene scene = new(bones);

        Assert.Equal(offer, scene.Board.OfferOf(Trick.Spin));
        Assert.Equal(missing, scene.Board.MissingBonesFor(Trick.Spin));
        Assert.Equal(offer == TrickOffer.Teach, scene.Board.CanPress(Trick.Spin));
    }

    [Fact]
    public void LearnsThenGetsPraisedThenKnowsIt()
    {
        TrickScene scene = new(bones: 8);

        scene.Board.Press(Trick.Spin);
        Assert.Equal(TrickOffer.Learning, scene.Board.OfferOf(Trick.Spin));
        Assert.False(scene.Board.CanPress(Trick.Spin));

        scene.RunUntil(() => scene.Finished == 1);
        Assert.Equal(TrickOffer.Praise, scene.Board.OfferOf(Trick.Spin));
        Assert.False(scene.Board.CanPress(Trick.Spin));

        int ticks = (int)(scene.Settings.TrickPraiseFor / scene.Settings.TickInterval);
        scene.Run(ticks - 1);
        Assert.Equal(TrickOffer.Praise, scene.Board.OfferOf(Trick.Spin));

        scene.Run(4);
        Assert.Equal(TrickOffer.Known, scene.Board.OfferOf(Trick.Spin));
        Assert.True(scene.Board.CanPress(Trick.Spin));
    }

    [Theory]
    [InlineData(8)]
    [InlineData(7)]
    public void ATrickHeDoesNotKnowIsSecret(int bones)
    {
        TrickScene scene = new(bones, knows: Trick.GivePaw);

        Assert.True(scene.Board.IsSecret(Trick.Spin));
        Assert.False(scene.Board.IsSecret(Trick.GivePaw));
    }

    [Fact]
    public void ATrickStaysSecretUntilHeHasLearnedIt()
    {
        TrickScene scene = new(bones: 8);

        scene.Board.Press(Trick.Spin);
        Assert.True(scene.Board.IsSecret(Trick.Spin));

        scene.RunUntil(() => scene.Finished == 1);
        Assert.False(scene.Board.IsSecret(Trick.Spin));
    }

    [Fact]
    public void AGrabEndsTheLearning()
    {
        TrickScene scene = new(bones: 8);
        scene.Board.Press(Trick.Spin);

        scene.Pet.Handle(PetEvent.DragStarted);

        Assert.Equal(TrickOffer.Praise, scene.Board.OfferOf(Trick.Spin));
    }

    [Fact]
    public void DoesAKnownTrickWithoutPraiseOrPay()
    {
        TrickScene scene = new(bones: 3, knows: Trick.GivePaw);

        scene.Board.Press(Trick.GivePaw);
        scene.RunUntil(() => scene.Finished == 1);

        Assert.Equal([ClipNames.PawUp], scene.Tricks);
        Assert.Equal(TrickOffer.Known, scene.Board.OfferOf(Trick.GivePaw));
        Assert.Equal(3, scene.Bones.Count);
    }

    [Fact]
    public void AskingForAKnownTrickClosesTheMenu()
    {
        TrickScene scene = new(knows: Trick.GivePaw);
        scene.Menu.Open();

        scene.Board.Press(Trick.GivePaw);

        Assert.False(scene.Menu.IsOpen);
        scene.RunUntil(() => scene.Finished == 1);
        Assert.Equal([ClipNames.PawUp], scene.Tricks);
    }

    [Fact]
    public void TeachingKeepsTheMenuOpenSoYouSeeThePraise()
    {
        TrickScene scene = new(bones: 8);
        scene.Menu.Open();

        scene.Board.Press(Trick.Spin);
        scene.RunUntil(() => scene.Finished == 1);

        Assert.True(scene.Menu.IsOpen);
        Assert.Equal(TrickOffer.Praise, scene.Board.OfferOf(Trick.Spin));
    }

    [Theory]
    [InlineData(Trick.Backflip)]
    [InlineData(Trick.Kiss)]
    public void TeachingATrickHeRunsOffForClosesTheMenu(Trick trick)
    {
        TrickScene scene = new(bones: 25);
        scene.Run(4);
        scene.Menu.Open();

        scene.Board.Press(trick);

        Assert.False(scene.Menu.IsOpen);
        Assert.Equal(TrickOffer.Learning, scene.Board.OfferOf(trick));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheBackflipIsOffWithoutAFreeWall(bool knowsIt)
    {
        TrickScene scene = new(bones: 25, knows: knowsIt ? [Trick.Backflip] : []);
        scene.Run(4);
        Assert.False(scene.Board.HasNoWallFor(Trick.Backflip));
        Assert.True(scene.Board.CanPress(Trick.Backflip));
        int changes = 0;
        scene.Board.Changed += () => changes++;

        scene.Monitors = [new(-1920, 0, 1920, 1032), new(0, 0, 1920, 1032), new(1920, 0, 1920, 1032)];
        scene.Run(4);

        Assert.True(scene.Board.HasNoWallFor(Trick.Backflip));
        Assert.False(scene.Board.CanPress(Trick.Backflip));
        Assert.False(scene.Board.HasNoWallFor(Trick.Spin));
        Assert.True(scene.Board.CanPress(Trick.Spin));
        Assert.Equal(1, changes);
        scene.Board.Press(Trick.Backflip);
        Assert.Equal(25, scene.Bones.Count);
    }

    [Fact]
    public void KeepsTheMenuOpenWhenHeIsStillBusyWithATrick()
    {
        TrickScene scene = new(knows: Trick.GivePaw);
        scene.Board.Press(Trick.GivePaw);
        scene.Menu.Open();

        scene.Board.Press(Trick.GivePaw);

        Assert.True(scene.Menu.IsOpen);
    }

    [Fact]
    public void TeachesNothingNewWhileATrickIsGoingOn()
    {
        TrickScene scene = new(bones: 10, knows: Trick.GivePaw);

        scene.Board.Press(Trick.GivePaw);
        Assert.False(scene.Board.CanPress(Trick.Spin));

        scene.RunUntil(() => scene.Finished == 1);
        Assert.True(scene.Board.CanPress(Trick.Spin));
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(19, false)]
    [InlineData(0, false)]
    public void EveryButtonIsOffWhenHeIsTired(double energy, bool on)
    {
        TrickScene scene = new(bones: 10, knows: Trick.GivePaw);
        scene.Meters.SetForDebugging(energy, mood: 100);

        Assert.Equal(!on, scene.Board.IsTooTired);
        Assert.Equal(on, scene.Board.CanPress(Trick.GivePaw));
        Assert.Equal(on, scene.Board.CanPress(Trick.Spin));

        scene.Board.Press(Trick.Spin);
        Assert.Equal(on, scene.Known.Knows(Trick.Spin));
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(19, false)]
    [InlineData(0, false)]
    public void EveryButtonIsOffWhenHeIsTooHungry(double food, bool on)
    {
        TrickScene scene = new(bones: 10, knows: Trick.GivePaw);
        scene.Hunger.Ate();
        scene.Hunger.UseFood(100 - food);

        Assert.Equal(!on, scene.Board.IsTooHungry);
        Assert.False(scene.Board.IsTooTired);
        Assert.Equal(on, scene.Board.CanPress(Trick.GivePaw));
        Assert.Equal(on, scene.Board.CanPress(Trick.Spin));

        scene.Board.Press(Trick.Spin);
        Assert.Equal(on, scene.Known.Knows(Trick.Spin));
        Assert.Equal(on ? 2 : 10, scene.Bones.Count);
    }

    [Fact]
    public void TellsWhenAButtonChanges()
    {
        TrickScene scene = new(bones: 8);
        List<TrickOffer> shown = [];
        scene.Board.Changed += () => shown.Add(scene.Board.OfferOf(Trick.Spin));

        scene.Board.Press(Trick.Spin);
        scene.RunUntil(() => scene.Board.OfferOf(Trick.Spin) == TrickOffer.Known);

        Assert.Equal([TrickOffer.Learning, TrickOffer.Praise, TrickOffer.Known], shown.SkipWhile(offer => offer != TrickOffer.Learning).Distinct());
    }
}
