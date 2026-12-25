using Core.Pet;

namespace Core.Rope;

public record RopeWalk(Facing Facing, IReadOnlyList<string> Clips, double Stretch = 1);
