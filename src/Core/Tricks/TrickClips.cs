using Core.Animation;

namespace Core.Tricks;

public static class TrickClips
{
    public static string Of(Trick trick)
    {
        return trick switch
        {
            Trick.Spin => ClipNames.HappySpin,
            Trick.RollOver => ClipNames.TrickRoll,
            _ => ClipNames.TrickPaw,
        };
    }
}
