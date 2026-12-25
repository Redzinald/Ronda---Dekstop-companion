using Core.Animation;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.BoneCollect;

public class BoneShow(ISystemAnimations animations, TimeProvider time, RondaSettings settings)
{
    private CollectFlight? _flight;
    private bool _hasLanded;

    public event Action? Started;

    public event Action<Coordinates>? TookOff;

    public event Action<Coordinates>? Landed;

    public void Start(Coordinates bone, SpaceWithoutTaskbar workArea, double scale)
    {
        _flight = new CollectFlight(bone, workArea, scale, animations, time, settings);
        _hasLanded = false;
        if (_flight.Now is { HasLanded: false } start)
        {
            TookOff?.Invoke(start.Center);
        }

        Started?.Invoke();
    }

    public BoneShowLook? Step()
    {
        CollectMoment? moment = _flight?.Now;
        if (!_hasLanded && moment is { HasLanded: true })
        {
            _hasLanded = true;
            Landed?.Invoke(moment.Center);
        }

        return moment is null ? null : LookAt(moment);
    }

    private static BoneShowLook LookAt(CollectMoment moment)
    {
        Coordinates corner = moment.CornerOfFrame(SpriteFacts.BoneShowCenterX, SpriteFacts.BoneShowCenterY);
        return moment.Frame < SpriteFacts.BoneFlyFrames
            ? new BoneShowLook(SpriteFacts.BoneFlyStrip, moment.Frame, moment.Center, corner)
            : new BoneShowLook(SpriteFacts.BoneShineStrip, moment.Frame - SpriteFacts.BoneFlyFrames, moment.Center, corner);
    }
}
