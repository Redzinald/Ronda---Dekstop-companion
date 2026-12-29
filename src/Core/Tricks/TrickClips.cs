using Core.Animation;

namespace Core.Tricks;

public static class TrickClips
{
    public const int PawLevel = 6;
    public const int PawLowest = 16;

    public static string FirstOf(Trick trick)
    {
        return trick switch
        {
            Trick.Spin => ClipNames.HappySpin,
            Trick.RollOver => ClipNames.TrickRoll,
            Trick.HighFive => ClipNames.HighFiveStart,
            Trick.Backflip => ClipNames.StartRun,
            Trick.Kiss => ClipNames.KissTurn,
            _ => ClipNames.PawUp,
        };
    }

    public static string LoopAfter(Trick trick)
    {
        return trick switch
        {
            Trick.GivePaw => ClipNames.PawOfferLoop,
            Trick.HighFive => ClipNames.HighFiveLoop,
            _ => ClipNames.IdleLoop,
        };
    }

    public static string LastOf(Trick trick)
    {
        return trick switch
        {
            Trick.GivePaw => ClipNames.PawDown,
            Trick.HighFive => ClipNames.HighFiveEnd,
            Trick.Backflip => ClipNames.TrickFlip,
            Trick.Kiss => ClipNames.KissWag,
            _ => FirstOf(trick),
        };
    }

    public static string FailOf(Trick trick)
    {
        return trick switch
        {
            Trick.Spin => ClipNames.FailSpin,
            Trick.RollOver => ClipNames.FailRollOver,
            Trick.HighFive => ClipNames.FailHighFive,
            Trick.Backflip => ClipNames.FailBackflip,
            Trick.Kiss => ClipNames.FailKiss,
            _ => ClipNames.FailGivePaw,
        };
    }

    public static string UnderTheSign(bool isLearned)
    {
        return isLearned ? ClipNames.SignGlad : ClipNames.SignSad;
    }

    public static string AsTheSignDrops(bool isLearned)
    {
        return isLearned ? ClipNames.SignGladOver : ClipNames.SignSadOver;
    }

    public static string PawHold(int strip)
    {
        return $"{ClipNames.PawHoldPrefix}{strip}";
    }

    public static bool IsPawOut(string clip)
    {
        return clip == ClipNames.PawOfferLoop || clip.StartsWith(ClipNames.PawHoldPrefix, StringComparison.Ordinal);
    }
}
