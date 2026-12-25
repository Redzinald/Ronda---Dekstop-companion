using Core.Animation;
using Core.Settings;

namespace Core.Rope;

public class TugRules(RondaSettings settings)
{
    public TugMode Choose(TugMoment now)
    {
        TugMode wanted = Wanted(now);
        return now.FramesLeft > 0 && wanted != TugMode.Hang ? now.Mode : wanted;
    }

    public double PastLength(SpritePoint hand, SpritePoint mouth)
    {
        return double.Hypot(hand.X - mouth.X, hand.Y - mouth.Y) - settings.RopeLength;
    }

    public double Strength(TimeSpan pulledFor)
    {
        return Math.Max(settings.RopeStrengthLeast, 1 - (pulledFor / settings.RopeTiresIn));
    }

    public double ExtraForAHardTug(double pixelsPerSecond)
    {
        double times = pixelsPerSecond / settings.RopeHardTugFrom;
        return Math.Clamp(((times * times) - 1) * settings.RopeHardTugCosts, 0, settings.RopeHardTugMost);
    }

    private TugMode Wanted(TugMoment now)
    {
        double reach = settings.RopeLength + settings.RopeGive;
        double across = Math.Min(Math.Abs(now.Hand.X - now.Mouth.X), reach / 2);
        double upPastReach = settings.RopeStandingMouthRow - now.Hand.Y - Math.Sqrt((reach * reach) - (across * across));
        if (upPastReach > (now.Mode == TugMode.Hang ? settings.RopeLandsPast : settings.RopeHangsPast))
        {
            return TugMode.Hang;
        }

        if (upPastReach > settings.RopeRearsPast)
        {
            return TugMode.Rear;
        }

        if (now.PulledAcross > settings.RopeDragsFrom)
        {
            return TugMode.Slide;
        }

        double slackToStepBack = now.Mode == TugMode.Back ? settings.RopeSlackToStop : settings.RopeSlackToStepBack;
        if (PastLength(now.Hand, now.Mouth) < -slackToStepBack)
        {
            return TugMode.Back;
        }

        return now.IsShaking ? TugMode.Shake : TugMode.Loop;
    }
}
