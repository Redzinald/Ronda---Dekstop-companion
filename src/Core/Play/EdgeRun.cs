using Core.Ground;
using Core.Pet;

namespace Core.Play;

public record EdgeRun(Facing Facing, IReadOnlyList<string> Clips, double Stretch, SpaceWithoutTaskbar Onto, int Frames);
