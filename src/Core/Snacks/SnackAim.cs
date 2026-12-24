using Core.Animation;

namespace Core.Snacks;

public class SnackAim
{
    private const double LowestAngle = -36;
    private const double DegreesPerStrip = 12;
    private const double HighestAngle = LowestAngle + (DegreesPerStrip * (SnackClips.Strips - 1));
    private const double CountsAsUpBelow = -120;
    private const double LooksBelowHisEye = 4;
    private const double TurnsHisMouthWithin = 20;
    private const double LooksFromHisEyePast = 50;

    private static readonly SpritePoint Neck = new(34, 46);
    private static readonly SpritePoint Eye = new(22, 38);

    private readonly SpritePoint[] _takePoints;
    private readonly double[] _mouthAngles;

    public SnackAim(ClipCatalog clips)
    {
        _takePoints = [.. Enumerable.Range(0, SnackClips.Strips).Select(strip => TakePointOf(clips, SnackClips.Take(strip)))];
        _mouthAngles = [.. _takePoints.Select(point => AngleFrom(Neck, point))];
    }

    public SpritePoint TakePoint(int strip)
    {
        return _takePoints[strip];
    }

    public int StripFor(SpritePoint biscuit)
    {
        double look = AngleFrom(Eye, biscuit) + LooksBelowHisEye;
        double reach = AngleThatBringsHisMouthTo(biscuit);
        double farShare = Math.Clamp((DistanceToMouth(SnackClips.Level, biscuit) - TurnsHisMouthWithin) / (LooksFromHisEyePast - TurnsHisMouthWithin), 0, 1);
        double angle = (Limit(look) * farShare) + (Limit(reach) * (1 - farShare));
        return (int)Math.Round((angle - LowestAngle) / DegreesPerStrip);
    }

    public double DistanceToMouth(int strip, SpritePoint biscuit)
    {
        SpritePoint mouth = _takePoints[strip];
        return double.Hypot(biscuit.X - mouth.X, biscuit.Y - mouth.Y);
    }

    private double AngleThatBringsHisMouthTo(SpritePoint biscuit)
    {
        double toMouth = AngleFrom(Neck, biscuit);
        int strip = 0;
        while (strip < SnackClips.Strips - 2 && toMouth > _mouthAngles[strip + 1])
        {
            strip++;
        }

        double pastStrip = (toMouth - _mouthAngles[strip]) / (_mouthAngles[strip + 1] - _mouthAngles[strip]);
        return LowestAngle + (DegreesPerStrip * (strip + pastStrip));
    }

    private static SpritePoint TakePointOf(ClipCatalog clips, string clip)
    {
        return clips.SnackPointOf(clip, clips.TakenFrameOf(clip)!.Value)!;
    }

    private static double AngleFrom(SpritePoint from, SpritePoint to)
    {
        double angle = double.RadiansToDegrees(Math.Atan2(from.Y - to.Y, from.X - to.X));
        return angle < CountsAsUpBelow ? angle + 360 : angle;
    }

    private static double Limit(double angle)
    {
        return Math.Clamp(angle, LowestAngle, HighestAngle);
    }
}
