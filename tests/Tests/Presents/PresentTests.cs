using Core.Animation;
using Core.Clothes;
using Core.ClothesCollect;
using Core.Pet;

using Tests.BoneFetch;

namespace Tests.Presents;

public class PresentTests
{
    private static readonly ClothesPiece[] AllPieces = [.. ClothesCatalog.Pieces.Select(info => info.Piece)];

    [Fact]
    public void SentForAPresentHeTrotsInWithTheParcelAndOffersItUntilYouTakeIt()
    {
        BoneScene scene = new();
        scene.Menu.Open();
        scene.Trip.SendNow(forPresent: true);
        Assert.False(scene.Menu.IsOpen);

        scene.RunUntil(PetState.WithBone);
        Assert.Equal(ClipNames.CarryLoop, scene.Player.CurrentClip);
        Assert.NotNull(scene.Spot.Parcel);
        scene.RunUntil(ClipNames.BallHoldLoop);
        scene.Started.Clear();
        int x = scene.Position.X;
        scene.Run(TimeSpan.FromMinutes(5), userIsActive: false);

        Assert.InRange(x, 0, BoneScene.Main.Right - BoneScene.Width);
        Assert.Equal(x, scene.Position.X);
        Assert.Equal(PetState.WithBone, scene.Pet.State);
        Assert.NotNull(scene.Spot.Parcel);
        List<string> offers = [.. scene.Started.SkipWhile(clip => clip != ClipNames.OfferStart)];
        Assert.Single(offers, clip => clip == ClipNames.OfferStart);
        List<int> waits = [.. offers.Index().Where(each => each.Item == ClipNames.OfferWaitLoop).Select(each => each.Index)];
        Assert.All(waits.Prepend(0).Zip(waits), pair => Assert.InRange(pair.Second - pair.First - 1, 2, 5));
        Assert.All(offers.Skip(1), clip => Assert.True(clip is ClipNames.OfferLoop or ClipNames.OfferWaitLoop, clip));
    }

    [Fact]
    public void AClickOnTheParcelGivesAPieceWhichFliesFromThereAndLeavesTheMenuClosed()
    {
        BoneScene scene = WithThePresent();
        Coordinates parcel = scene.Bone;
        ClothesPiece[] missing = [.. AllPieces.Where(piece => !scene.Wardrobe.Owns(piece))];

        scene.ClickOnTheBone();

        ClothesPiece piece = Assert.Single(missing, scene.Wardrobe.Owns);
        ClothesShowLook? look = scene.ClothesShow.Step();
        Assert.Equal((piece, parcel), (look!.Item.Piece, look.PieceCenter));
        Assert.Null(scene.Spot.Parcel);
        Assert.Equal(ClipNames.BallGive, scene.Player.CurrentClip);
        Assert.False(scene.Menu.IsOpen);
        Assert.False(scene.Wardrobe.Wears(piece));
        Assert.Equal(0, scene.Bones.Count);
        scene.RunUntil(PetState.Idle);
    }

    [Fact]
    public void GivesOnlyPiecesYouDoNotOwnUntilYouHaveThemAllAndThen15Bones()
    {
        BoneScene scene = new();
        int missing = AllPieces.Count(piece => !scene.Wardrobe.Owns(piece));
        for (int left = missing; left > 0; left--)
        {
            Assert.Equal(left, AllPieces.Count(piece => !scene.Wardrobe.Owns(piece)));
            TakeAPresent(scene);
        }

        Assert.All(AllPieces, piece => Assert.True(scene.Wardrobe.Owns(piece)));
        Assert.Equal(0, scene.Bones.Count);

        TakeAPresent(scene);

        Assert.Equal(15, scene.Bones.Count);
        Assert.NotNull(scene.Show.Step());
        Assert.False(scene.Menu.IsOpen);
    }

    [Fact]
    public void TheDailyParcelHoldsTwoOrThreeBones()
    {
        BoneScene scene = new();
        scene.Run(TimeSpan.FromMinutes(1));
        scene.Time.Advance(TimeSpan.FromDays(1));
        scene.Hunger.Ate();
        scene.Meters.SetForDebugging(energy: 100, mood: 100);
        scene.Time.Advance(TimeSpan.FromHours(5.9));
        scene.Meters.SetForDebugging(energy: 100, mood: 100);

        scene.RunUntil(PetState.WithBone);
        scene.RunUntil(ClipNames.BallHoldLoop);
        scene.ClickOnTheBone();

        Assert.InRange(scene.Bones.Count, 2, 3);
        Assert.Null(scene.ClothesShow.Step());
    }

    [Fact]
    public void NeverGivesAPieceBoughtWhileHeWasWaitingWithTheParcel()
    {
        BoneScene scene = WithThePresent();
        scene.Wardrobe.Receive([.. AllPieces.Where(piece => piece != ClothesPiece.Cone)]);

        scene.ClickOnTheBone();

        Assert.Equal(ClothesPiece.Cone, scene.ClothesShow.Step()?.Item.Piece);
    }

    [Fact]
    public void ClickedWhileHeTrotsInItIsTakenOnceHeStops()
    {
        BoneScene scene = new();
        scene.Trip.SendNow(forPresent: true);
        scene.RunUntil(PetState.WithBone);
        scene.Run(TimeSpan.FromSeconds(1));

        scene.ClickOnTheBone();
        Assert.Null(scene.ClothesShow.Step());

        scene.RunUntil(ClipNames.BallGive);
        Assert.NotNull(scene.ClothesShow.Step());
    }

    [Fact]
    public void HasThePresentAgainAfterBeingPickedUp()
    {
        BoneScene scene = WithThePresent();

        scene.PickUpAndDrop();
        Assert.Null(scene.Spot.Parcel);
        scene.RunUntil(ClipNames.BallHoldLoop);

        Assert.NotNull(scene.Spot.Parcel);
        Assert.Equal(PetState.WithBone, scene.Pet.State);
    }

    [Fact]
    public void TheNextTripAfterAPresentBringsABoneAgain()
    {
        BoneScene scene = new();
        TakeAPresent(scene);

        scene.RunUntil(PetState.WithBone);

        Assert.Equal(ClipNames.BoneTrotLoop, scene.Player.CurrentClip);
        Assert.Null(scene.Spot.Parcel);
    }

    [Theory]
    [InlineData(20, ClipNames.CarryLoop)]
    [InlineData(19, ClipNames.BoneTrotLoop)]
    public void ABoneTripBringsTheFirstPresentFromBond20(double bond, string clip)
    {
        BoneScene scene = new();
        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond);

        scene.RunUntil(PetState.WithBone);

        Assert.Equal(clip, scene.Player.CurrentClip);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1400)]
    public void TheParcelIsWhereItIsDrawnAndCatchesTheMouseOnlyThere(int dogX)
    {
        BoneScene scene = new(dogX);
        scene.Trip.SendNow(forPresent: true);
        scene.RunUntil(ClipNames.BallHoldLoop);
        double left = scene.Spot.Parcel!.LeftInFrame(scene.Turning.Facing);
        Assert.Equal(scene.Position.X + (2 * left) + 12, scene.Bone.X);

        Assert.True(Catches(scene.Bone));
        Assert.True(Catches(scene.Bone + new Coordinates(12, 12)));
        Assert.False(Catches(scene.Bone + new Coordinates(13, 0)));

        bool Catches(Coordinates mouse) => scene.Spot.IsOnParcel(mouse, scene.Position, Play.FetchScene.Window);
    }

    private static BoneScene WithThePresent()
    {
        BoneScene scene = new();
        scene.Trip.SendNow(forPresent: true);
        scene.RunUntil(ClipNames.BallHoldLoop);
        return scene;
    }

    private static void TakeAPresent(BoneScene scene)
    {
        scene.Meters.SetForDebugging(energy: 100, mood: 100);
        scene.Trip.SendNow(forPresent: true);
        scene.RunUntil(PetState.WithBone);
        scene.RunUntil(ClipNames.BallHoldLoop);
        scene.ClickOnTheBone();
        scene.RunUntil(PetState.Idle);
    }

    [Fact]
    public void WaitsQuietlyFromTheFirstOfferWaitLoopUntilThePresentIsOpened()
    {
        BoneScene scene = WithThePresent();
        scene.RunUntil(ClipNames.OfferLoop);
        Assert.False(scene.Trip.WaitsQuietly);

        scene.RunUntil(ClipNames.OfferWaitLoop);
        scene.RunUntil(ClipNames.OfferLoop);
        Assert.True(scene.Trip.WaitsQuietly);
        Assert.False(scene.Trip.GivesPresent);

        scene.ClickOnTheBone();
        Assert.False(scene.Trip.WaitsQuietly);
        Assert.True(scene.Trip.GivesPresent);

        scene.RunUntil(PetState.Idle);
        Assert.False(scene.Trip.GivesPresent);
    }
}
