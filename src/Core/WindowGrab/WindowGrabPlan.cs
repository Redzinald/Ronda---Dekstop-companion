using Core.Pet;

namespace Core.WindowGrab;

public record WindowGrabPlan(AppWindow Window, WindowBite Bite, string BiteClip, int SpotX, int Loops, Facing WalkFacing, IReadOnlyList<string> WalkClips, double WalkStretch);
