using Core.Animation;

namespace Core.Rope;

public record TugMoment(SpritePoint Hand, SpritePoint Mouth, double PulledAcross, bool IsShaking, TugMode Mode, int FramesLeft);
