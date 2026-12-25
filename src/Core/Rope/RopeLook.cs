using Core.Animation;
using Core.Pet;

namespace Core.Rope;

public record RopeLook(IReadOnlyList<SpritePoint> Points, bool HasKnotAtBothEnds, bool IsInHand, Facing Facing, Coordinates TopLeft);
