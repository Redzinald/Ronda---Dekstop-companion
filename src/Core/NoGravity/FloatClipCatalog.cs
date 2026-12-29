using System.Text.Json;

namespace Core.NoGravity;

public class FloatClipCatalog(IReadOnlyDictionary<string, FloatClip> clips)
{
    private const int StepsInACircle = 60;
    private const int StepsInAQuarter = 15;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyDictionary<string, FloatClip> Clips => clips;

    public FloatClip Of(string clip)
    {
        return clips[clip];
    }

    public FloatPose PoseAt(string clip, int frame, double angle, bool facesRight)
    {
        if (clips[clip].Angles == 1)
        {
            return new FloatPose(clip, frame, Row: 0, QuarterTurns: 0, facesRight);
        }

        int step = (int)Math.Floor(((facesRight ? -angle : angle) / Math.Tau * StepsInACircle) + 0.5) % StepsInACircle;
        step = (step + StepsInACircle) % StepsInACircle;
        return new FloatPose(clip, frame, step % StepsInAQuarter, step / StepsInAQuarter, facesRight);
    }

    public FloatPicture PictureOf(FloatPose pose)
    {
        return clips[pose.Clip].Pictures[pose.Row][pose.Frame];
    }

    public BodyEdges EdgesOf(FloatPose pose)
    {
        BodyEdges edges = PictureOf(pose).Edges;
        for (int turn = 0; turn < pose.QuarterTurns; turn++)
        {
            edges = edges.QuarterTurned();
        }

        return pose.FacesRight ? edges.Mirrored() : edges;
    }

    public SheetPixel? PixelUnder(FloatPose pose, double x, double y)
    {
        FloatPicture picture = PictureOf(pose);
        (double column, double row) = pose.Unturned(x, y);
        column = Math.Floor(column - picture.Edges.Left);
        row = Math.Floor(row - picture.Edges.Top);
        return column >= 0 && row >= 0 && column < picture.Width && row < picture.Height
            ? new SheetPixel(pose.Clip, picture.X + (int)column, picture.Y + (int)row)
            : null;
    }

    public static FloatClipCatalog Parse(string json)
    {
        FloatFile file = JsonSerializer.Deserialize<FloatFile>(json, JsonOptions)!;
        return new FloatClipCatalog(file.Clips.ToDictionary(
            clip => clip.Key,
            clip => new FloatClip(
                clip.Value.File,
                clip.Value.Fps,
                clip.Value.Frames,
                clip.Value.TouchFrame,
                clip.Value.LeaveFrame,
                [.. clip.Value.Pictures.Select(row => row.Select(PictureFrom).ToList())])));
    }

    private static FloatPicture PictureFrom(int[] numbers)
    {
        return new FloatPicture(
            numbers[0],
            numbers[1],
            new BodyEdges(numbers[2], numbers[3], numbers[4], numbers[5], numbers[6], numbers[7], numbers[8], numbers[9]));
    }

    private sealed record FloatFile(Dictionary<string, FloatClipJson> Clips);

    private sealed record FloatClipJson(string File, double Fps, int Frames, int TouchFrame, int LeaveFrame, int[][][] Pictures);
}
