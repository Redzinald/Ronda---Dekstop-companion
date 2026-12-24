using Core.Animation;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.BoneCollect;

public class BoneShow(ISystemAnimations animations, TimeProvider time, RondaSettings settings)
{
    private CollectFlight? _flight;

    public event Action? Started;

    public BoneShowLook? Now => _flight?.Now is { } moment ? LookAt(moment) : null;

    public void Start(Coordinates bone, SpaceWithoutTaskbar workArea, double scale)
    {
        _flight = new CollectFlight(bone, workArea, scale, animations, time, settings);
        Started?.Invoke();
    }

    private static BoneShowLook LookAt(CollectMoment moment)
    {
        Coordinates corner = moment.CornerOfFrame(SpriteFacts.BoneShowCenterX, SpriteFacts.BoneShowCenterY);
        return moment.Frame < SpriteFacts.BoneFlyFrames
            ? new BoneShowLook(SpriteFacts.BoneFlyStrip, moment.Frame, moment.Center, corner)
            : new BoneShowLook(SpriteFacts.BoneShineStrip, moment.Frame - SpriteFacts.BoneFlyFrames, moment.Center, corner);
    }
}
