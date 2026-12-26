using System.Text.Json;

namespace Core.Animation;

public class ClipCatalog(IReadOnlyDictionary<string, ClipInfo> clips)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public int FramesOf(string clip)
    {
        return clips[clip].Frames;
    }

    public bool IsLastFrame(string clip, int frame)
    {
        return frame == FramesOf(clip) - 1;
    }

    public SpritePoint? AnchorOf(string clip, int frame)
    {
        return clips[clip].Anchors?[frame];
    }

    public int? LowestRowOf(string clip, int frame)
    {
        return clips[clip].LowestRows?[frame];
    }

    public double MoveOf(string clip, int frame)
    {
        return clips[clip].Moves?[frame] ?? 0;
    }

    public double RiseOf(string clip, int frame)
    {
        return clips[clip].Rises?[frame] ?? 0;
    }

    public double DistanceOf(string clip)
    {
        return clips[clip].Moves?.Sum() ?? 0;
    }

    public double? BowlXOf(string clip, int frame)
    {
        return clips[clip].BowlX?[frame];
    }

    public double BowlYOf(string clip, int frame)
    {
        return clips[clip].BowlY?[frame] ?? 0;
    }

    public int? BowlPictureOf(string clip, int frame)
    {
        return clips[clip].BowlPicture?[frame];
    }

    public int? BiteFrameOf(string clip)
    {
        return clips[clip].BiteOnFrame;
    }

    public SpritePoint? BallPointOf(string clip, int frame)
    {
        ClipInfo info = clips[clip];
        return PointAt(info.BallX, info.BallY, frame);
    }

    public SpritePoint? BonePointOf(string clip, int frame)
    {
        ClipInfo info = clips[clip];
        return PointAt(info.BoneX, info.BoneY, frame);
    }

    public SpritePoint? SnackPointOf(string clip, int frame)
    {
        ClipInfo info = clips[clip];
        return PointAt(info.SnackX, info.SnackY, frame);
    }

    public SpritePoint? PawPointOf(string clip, int frame)
    {
        ClipInfo info = clips[clip];
        return PointAt(info.PawX, info.PawY, frame);
    }

    public SpritePoint? RopePointOf(string clip, int frame)
    {
        ClipInfo info = clips[clip];
        return PointAt(info.RopeX, info.RopeY, frame);
    }

    public double PullOf(string clip, int frame)
    {
        return clips[clip].Pulls?[frame] ?? 0;
    }

    public SpritePoint? TeethPointOf(string clip, int frame)
    {
        ClipInfo info = clips[clip];
        return PointAt(info.TeethX, info.TeethY, frame);
    }

    public SpritePoint? DuckPointOf(string clip, int frame)
    {
        ClipInfo info = clips[clip];
        return PointAt(info.DuckX, info.DuckY, frame);
    }

    public double DuckAngleOf(string clip, int frame)
    {
        return clips[clip].DuckAngle?[frame] ?? 0;
    }

    public int? DuckLeavesFrameOf(string clip)
    {
        return clips[clip].DuckLeavesFrame;
    }

    public int? TakenFrameOf(string clip)
    {
        return clips[clip].TakenFrame;
    }

    public int? CatchFrameOf(string clip)
    {
        return clips[clip].CatchFrame;
    }

    public TimeSpan FrameDurationOf(string clip)
    {
        return TimeSpan.FromSeconds(1 / clips[clip].Fps);
    }

    public int FrameAt(string clip, double seconds)
    {
        ClipInfo info = clips[clip];
        return (int)(seconds * info.Fps) % info.Frames;
    }

    public ClipCatalog With(IReadOnlyDictionary<string, ClipInfo> more)
    {
        return new ClipCatalog(clips.Concat(more).ToDictionary());
    }

    public static ClipCatalog Parse(string json)
    {
        AnimationFile file = JsonSerializer.Deserialize<AnimationFile>(json, JsonOptions)!;
        return new ClipCatalog(file.Clips.ToDictionary(
            clip => clip.Key,
            clip => new ClipInfo(
                clip.Value.Frames,
                clip.Value.Anchor?.Select(point => new SpritePoint(point[0], point[1])).ToList(),
                clip.Value.LowestRow,
                clip.Value.MovePxPerFrame,
                clip.Value.Fps ?? SpriteFacts.Fps,
                clip.Value.BowlX,
                clip.Value.BowlY,
                clip.Value.BiteOnFrame,
                clip.Value.BallX,
                clip.Value.BallY,
                clip.Value.CatchFrame,
                clip.Value.BoneX,
                clip.Value.BoneY,
                clip.Value.TakenFrame,
                clip.Value.SnackX,
                clip.Value.SnackY,
                clip.Value.BowlPicture,
                clip.Value.PawX,
                clip.Value.PawY,
                clip.Value.MoveUpPxPerFrame,
                clip.Value.TeethX,
                clip.Value.TeethY,
                clip.Value.RopeX,
                clip.Value.RopeY,
                clip.Value.Pull,
                clip.Value.DuckX,
                clip.Value.DuckY,
                clip.Value.DuckAngle,
                clip.Value.DuckLeavesFrame)));
    }

    private static SpritePoint? PointAt(IReadOnlyList<double?>? xs, IReadOnlyList<double?>? ys, int frame)
    {
        return xs?[frame] is { } x && ys?[frame] is { } y ? new SpritePoint(x, y) : null;
    }

    private sealed record AnimationFile(Dictionary<string, ClipJson> Clips);

    private sealed record ClipJson(int Frames, double[][]? Anchor, int[]? LowestRow, double[]? MovePxPerFrame, double? Fps, double?[]? BowlX, double[]? BowlY, int? BiteOnFrame, double?[]? BallX, double?[]? BallY, int? CatchFrame, double?[]? BoneX, double?[]? BoneY, int? TakenFrame, double?[]? SnackX, double?[]? SnackY, int?[]? BowlPicture, double?[]? PawX, double?[]? PawY, double[]? MoveUpPxPerFrame, double?[]? TeethX, double?[]? TeethY, double?[]? RopeX, double?[]? RopeY, double[]? Pull, double?[]? DuckX, double?[]? DuckY, double?[]? DuckAngle, int? DuckLeavesFrame);
}
