using Core.Animation;
using Core.Attention;
using Core.BoneCollect;
using Core.BoneFetch;
using Core.BowlFetch;
using Core.ClothesCollect;
using Core.Duck;
using Core.Feeding;
using Core.Hiding;
using Core.NoGravity;
using Core.Pet;
using Core.Play;
using Core.Rope;
using Core.Rulebook;
using Core.Shop;
using Core.Sound;
using Core.Tricks;

namespace App.Services;

public class FrameSounds(ClipPlayer player, SoundChooser chooser, SoundPlayer sounds, BoneTrip bone, BowlTrip bowl, RopeTrip rope, ComingToYou coming, Feeding feeding, Ball ball, SqueakyDuck duck, BoneShow boneShow, ClothesShow clothesShow, BookShow bookShow, PawShaking pawShaking, TrickSign trickSign, Bones bones, FloatEffects floating, FullscreenHiding hiding)
{
    private SoundMoment Now => new()
    {
        WaitsQuietly = bone.WaitsQuietly || bowl.WaitsQuietly,
        StepsAreHeard = coming.StepsAreHeard,
        HasReachedYou = coming.HasReachedYou,
        GivesPresent = bone.GivesPresent,
        PlaysWithTheRope = rope.IsOn,
        BiteLoudness = feeding.BiteLoudness,
    };

    public void Start()
    {
        player.FrameStarted += (clip, frame) => sounds.Play(chooser.ForFrame(clip, frame, Now));
        ball.Landed += speed => sounds.Play(chooser.ForBounce(speed));
        duck.Squeaked += squeak => sounds.Play(chooser.ForDuck(squeak));
        boneShow.TookOff += at => PlayCollect(SoundNames.CollectFly, at);
        boneShow.Landed += at => PlayCollect(SoundNames.CollectBone, at);
        clothesShow.TookOff += at => PlayCollect(SoundNames.CollectFly, at);
        clothesShow.Landed += at => PlayCollect(SoundNames.CollectClothes, at);
        bookShow.Sounded += sound => sounds.Play(chooser.ForBook(sound));
        pawShaking.Taken += () => sounds.Play(chooser.ForCollect(SoundNames.Pat, hiding.IsHidden));
        trickSign.Sounded += sound => sounds.Play(chooser.ForCollect(sound.Sound, hiding.IsHidden, sound.Loudness));
        floating.Sounded += sound => sounds.Play(chooser.ForNoGravity(sound));
        bones.Spent += () => sounds.Play(chooser.ForCollect(SoundNames.Buy, isShowHidden: false));
    }

    private void PlayCollect(string sound, Coordinates at)
    {
        sounds.Play(chooser.ForCollect(sound, hiding.Covers(at)));
    }
}
