namespace Core.Animation;

public record ClipInfo(int Frames, IReadOnlyList<SpritePoint>? Anchors = null, IReadOnlyList<int>? LowestRows = null, IReadOnlyList<double>? Moves = null, double Fps = SpriteFacts.Fps, IReadOnlyList<double?>? BowlX = null, IReadOnlyList<double>? BowlY = null, int? BiteOnFrame = null, IReadOnlyList<double?>? BallX = null, IReadOnlyList<double?>? BallY = null, int? CatchFrame = null, IReadOnlyList<double?>? BoneX = null, IReadOnlyList<double?>? BoneY = null);
