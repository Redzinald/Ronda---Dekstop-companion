using Core.Animation;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.BoneCollect;

public class BoneShow(ISystemAnimations animations, TimeProvider time, RondaSettings settings)
{
    private Coordinates? _from;
    private Coordinates _to = new(0, 0);
    private double _scale;
    private long _startedAt;
    private bool _flies;

    public event Action? Started;

    public BoneShowLook? Now
    {
        get
        {
            if (_from is null)
            {
                return null;
            }

            TimeSpan elapsed = time.GetElapsedTime(_startedAt);
            if (!_flies)
            {
                return elapsed < settings.BoneStillShown ? LookAt(SpriteFacts.BoneShineStrip, SpriteFacts.BoneStillFrame, _to) : null;
            }

            if (elapsed < settings.BoneFlight)
            {
                double progress = elapsed / settings.BoneFlight;
                return LookAt(SpriteFacts.BoneFlyStrip, (int)(SpriteFacts.BoneFlyFrames * progress), OnThePath(_from, progress));
            }

            int frame = (int)((elapsed - settings.BoneFlight).TotalSeconds * SpriteFacts.BoneShineFps);
            return frame < SpriteFacts.BoneShineFrames ? LookAt(SpriteFacts.BoneShineStrip, frame, _to) : null;
        }
    }

    public void Start(Coordinates bone, SpaceWithoutTaskbar workArea, double scale)
    {
        _from = bone;
        _to = new Coordinates(
            workArea.X + (workArea.Width / 2),
            workArea.Y + (workArea.Height / 2) - (int)Math.Round(SpriteFacts.BoneRestsAboveMiddle * scale));
        _scale = scale;
        _startedAt = time.GetTimestamp();
        _flies = animations.AreOn;
        Started?.Invoke();
    }

    private Coordinates OnThePath(Coordinates from, double progress)
    {
        double eased = settings.BoneFlightEasing.Ease(progress);
        double rest = 1 - eased;
        double bendX = from.X + (settings.BoneFlightBend * (_to.X - from.X));
        double x = (rest * rest * from.X) + (2 * rest * eased * bendX) + (eased * eased * _to.X);
        double y = (rest * rest * from.Y) + (2 * rest * eased * _to.Y) + (eased * eased * _to.Y);
        return new Coordinates((int)Math.Round(x), (int)Math.Round(y));
    }

    private BoneShowLook LookAt(string strip, int frame, Coordinates bone)
    {
        Coordinates boneInFrame = new Coordinates(SpriteFacts.BoneShowCenterX, SpriteFacts.BoneShowCenterY) * _scale;
        return new BoneShowLook(strip, frame, bone, bone - boneInFrame);
    }
}
