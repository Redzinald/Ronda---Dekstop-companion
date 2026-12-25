using Core.Ground;
using Core.Pet;

namespace Core.Tricks;

public record KissPlace(MonitorBounds Monitor, Coordinates Dog, DogWindowDimensions Window, Facing Facing);
