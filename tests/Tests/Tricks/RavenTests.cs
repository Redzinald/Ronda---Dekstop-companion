using Core.Animation;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Play;

namespace Tests.Tricks;

public class RavenTests
{
    [Theory]
    [InlineData(Facing.Left)]
    [InlineData(Facing.Right)]
    public void FliesOverHimOnItsFrameAndOnAcrossTheScreen(Facing facing)
    {
        BoneScene scene = new(900, learns: false);
        scene.Turning.Face(facing);
        scene.Bones.Add(8);
        Assert.True(scene.Teaching.TryTeach(Trick.Spin));

        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.FailSpin && scene.Player.CurrentFrame == 54);
        RavenLook over = scene.Raven.Look!;
        Assert.Equal((900 / 2) + facing.InFrame(50) - 36, over.Left, 6);
        Assert.Equal(9, over.Top, 6);
        Assert.Equal(4, over.Picture);
        Assert.Equal(facing, over.Facing);
        Assert.Equal(FetchScene.StandingTop + ((-19 - 40) * 2), scene.Raven.Strip!.Y);

        scene.Run(scene.Settings.TickInterval);
        Assert.Equal(over.Left + (facing == Facing.Left ? 4.3 : -4.3), scene.Raven.Look!.Left, 6);

        double last = 0;
        scene.RunUntil(() =>
        {
            last = scene.Raven.Look?.Left ?? last;
            return scene.Raven.Look is null;
        });
        Assert.InRange(last, facing == Facing.Left ? 955 : -72, facing == Facing.Left ? 960 : -67);
    }
}
