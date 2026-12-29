using Core.Animation;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;

namespace Tests.Tricks;

public class TeachingTests
{
    [Theory]
    [InlineData(Trick.GivePaw, 3)]
    [InlineData(Trick.Spin, 8)]
    [InlineData(Trick.RollOver, 15)]
    [InlineData(Trick.HighFive, 5)]
    [InlineData(Trick.Kiss, 15)]
    public void SpendsTheBonesAndSavesTheTrickAtOnce(Trick trick, int price)
    {
        TrickScene scene = new(bones: 20);

        Assert.True(scene.Teaching.TryTeach(trick));

        Assert.Equal(20 - price, scene.Store.Saved.Bones);
        Assert.Equal([trick], scene.Store.Saved.Tricks);
        Assert.True(new KnownTricks(scene.Store).Knows(trick));
    }

    [Fact]
    public void ExactlyEnoughBonesTeachItAndOneTooFewDoNot()
    {
        TrickScene enough = new(bones: 15);
        TrickScene oneTooFew = new(bones: 14);

        Assert.True(enough.Teaching.TryTeach(Trick.RollOver));
        Assert.False(oneTooFew.Teaching.TryTeach(Trick.RollOver));

        Assert.Equal(0, enough.Bones.Count);
        Assert.Equal(14, oneTooFew.Bones.Count);
        Assert.False(oneTooFew.Known.Knows(Trick.RollOver));
    }

    [Fact]
    public void DoesTheNewTrickAtOnce()
    {
        TrickScene scene = new(bones: 15);

        _ = scene.Teaching.TryTeach(Trick.RollOver);
        scene.RunUntil(() => scene.Finished == 1);

        Assert.Equal([ClipNames.TrickRoll], scene.Tricks);
    }

    [Fact]
    public void KeepsTheTrickWhenAGrabCutsItShort()
    {
        TrickScene scene = new(bones: 10);
        _ = scene.Teaching.TryTeach(Trick.Spin);

        scene.Pet.Handle(PetEvent.DragStarted);

        Assert.True(scene.Known.Knows(Trick.Spin));
    }

    [Fact]
    public void TakesNoBonesForATrickHeKnows()
    {
        TrickScene scene = new(bones: 10, knows: Trick.Spin);

        Assert.False(scene.Teaching.TryTeach(Trick.Spin));

        Assert.Equal(10, scene.Bones.Count);
    }

    [Fact]
    public void TakesNoBonesWhileAnotherTrickIsGoingOn()
    {
        TrickScene scene = new(bones: 10, knows: Trick.Spin);
        scene.Performing.Request(Trick.Spin);

        Assert.False(scene.Teaching.TryTeach(Trick.GivePaw));

        Assert.Equal(10, scene.Bones.Count);
        Assert.False(scene.Known.Knows(Trick.GivePaw));
    }

    [Fact]
    public void BarksOnlyUnderTheSignAfterANewTrick()
    {
        TrickScene scene = new(bones: 10);
        _ = scene.Teaching.TryTeach(Trick.GivePaw);

        scene.RunUntil(() => scene.Finished == 1);
        scene.Run(200);

        Assert.Single(scene.Frames, each => each.Clip == ClipNames.SignGlad && each.Frame == 0);
        Assert.DoesNotContain(scene.Frames, each => each.Clip == ClipNames.HappyBarkOnce);
        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void NoSignComesUpForATrickHeAlreadyKnew()
    {
        TrickScene scene = new(knows: Trick.GivePaw);
        scene.Performing.Request(Trick.GivePaw);

        scene.RunUntil(() => scene.Finished == 1);
        scene.Run(200);

        Assert.DoesNotContain(scene.Frames, each => each.Clip == ClipNames.SignGlad);
    }

    [Fact]
    public void HasHisTreatOnlyAfterTheSignForANewTrick()
    {
        BoneScene scene = new();
        scene.Bones.Add(3);
        Assert.True(scene.Teaching.TryTeach(Trick.GivePaw));

        scene.GiveHimTheOfferedSnack();
        scene.RunUntil(ClipNames.SnackSit);

        Assert.Equal([ClipNames.PawDown, ClipNames.SignGlad, ClipNames.SignGladOver, ClipNames.SnackSit], scene.Started.Where(clip => clip != ClipNames.IdleLoop).TakeLast(4));
    }
}
