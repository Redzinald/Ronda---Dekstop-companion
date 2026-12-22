using Core.Animation;

namespace Core.Petting;

public record PetClips(string Start, string Loop, string End)
{
    public static PetClips Of(PetKind kind)
    {
        return kind switch
        {
            PetKind.Pats => new(ClipNames.PatStart, ClipNames.PatLoop, ClipNames.PatEnd),
            PetKind.Belly => new(ClipNames.BellyStart, ClipNames.BellyLoop, ClipNames.BellyEnd),
            PetKind.Cursor => new(ClipNames.PetCursorStart, ClipNames.PetCursorLoop, ClipNames.PetCursorEnd),
            _ => new(ClipNames.PetStart, ClipNames.PetLoop, ClipNames.PetEnd),
        };
    }
}
