using Core.Animation;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.BoneCollect;

public class CollectFlight(Coordinates from, SpaceWithoutTaskbar workArea, double scale, ISystemAnimations animations, TimeProvider time, RondaSettings settings)
{
    private readonly Coordinates _to = new(
        workArea.X + (workArea.Width / 2),
        workArea.Y + (workArea.Height / 2) - (int)Math.Round(SpriteFacts.BoneRestsAboveMiddle * scale));

    private readonly long _startedAt = time.GetTimestamp();
    private readonly bool _flies = animations.AreOn;

    public CollectMoment? Now
    {
        get
        {
            TimeSpan elapsed = time.GetElapsedTime(_startedAt);
            if (!_flies)
            {
                return elapsed < settings.BoneStillShown ? ShineAt(SpriteFacts.BoneStillFrame) : null;
            }

            if (elapsed < settings.BoneFlight)
            {
                double progress = elapsed / settings.BoneFlight;
                return new CollectMoment((int)(SpriteFacts.BoneFlyFrames * progress), OnThePath(progress), scale);
            }

            int frame = (int)((elapsed - settings.BoneFlight).TotalSeconds * SpriteFacts.BoneShineFps);
            return frame < SpriteFacts.BoneShineFrames ? ShineAt(frame) : null;
        }
    }

    private CollectMoment ShineAt(int frame)
    {
        return new CollectMoment(SpriteFacts.BoneFlyFrames + frame, _to, scale);
    }

    private Coordinates OnThePath(double progress)
    {
        double eased = settings.BoneFlightEasing.Ease(progress);
        double rest = 1 - eased;
        double bendX = from.X + (settings.BoneFlightBend * (_to.X - from.X));
        double x = (rest * rest * from.X) + (2 * rest * eased * bendX) + (eased * eased * _to.X);
        double y = (rest * rest * from.Y) + (2 * rest * eased * _to.Y) + (eased * eased * _to.Y);
        return new Coordinates((int)Math.Round(x), (int)Math.Round(y));
    }
}
