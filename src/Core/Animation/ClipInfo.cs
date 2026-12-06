namespace Core.Animation;

public record ClipInfo(int Frames, IReadOnlyList<SpritePoint>? Anchors = null, IReadOnlyList<int>? LowestRows = null);
