using Core.Animation;

namespace Core.BoneFetch;

public record CarryClips(string TrotLoop, string TrotStop, string HoldLoop)
{
    public static CarryClips Bone { get; } = new(ClipNames.BoneTrotLoop, ClipNames.BoneTrotStop, ClipNames.BoneHoldLoop);

    public static CarryClips Present { get; } = new(ClipNames.CarryLoop, ClipNames.CarryStop, ClipNames.BallHoldLoop);
}
