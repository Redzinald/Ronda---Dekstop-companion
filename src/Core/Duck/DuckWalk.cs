using Core.Pet;

namespace Core.Duck;

public record DuckWalk(Facing Facing, IReadOnlyList<string> Clips, double Stretch = 1);
