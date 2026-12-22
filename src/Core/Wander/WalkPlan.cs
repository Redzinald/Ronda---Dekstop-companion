using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Wander;

public record WalkPlan(Facing Facing, IReadOnlyList<string> Clips, SpaceWithoutTaskbar? JumpsOnto = null)
{
    public int Cycles => Clips.Count(clip => clip == ClipNames.WalkLoop);
}
