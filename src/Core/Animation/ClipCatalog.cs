using System.Text.Json;

namespace Core.Animation;

public class ClipCatalog(IReadOnlyDictionary<string, ClipInfo> clips)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public int FramesOf(string clip)
    {
        return clips[clip].Frames;
    }

    public SpritePoint? AnchorOf(string clip, int frame)
    {
        return clips[clip].Anchors?[frame];
    }

    public int? LowestRowOf(string clip, int frame)
    {
        return clips[clip].LowestRows?[frame];
    }

    public static ClipCatalog Parse(string json)
    {
        AnimationFile file = JsonSerializer.Deserialize<AnimationFile>(json, JsonOptions)!;
        return new ClipCatalog(file.Clips.ToDictionary(
            clip => clip.Key,
            clip => new ClipInfo(
                clip.Value.Frames,
                clip.Value.Anchor?.Select(point => new SpritePoint(point[0], point[1])).ToList(),
                clip.Value.LowestRow)));
    }

    private sealed record AnimationFile(Dictionary<string, ClipJson> Clips);

    private sealed record ClipJson(int Frames, double[][]? Anchor, int[]? LowestRow);
}
