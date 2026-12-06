using System.Text.Json;

namespace Core.Animation;

public class ClipCatalog(IReadOnlyDictionary<string, ClipInfo> clips)
{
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
        using JsonDocument document = JsonDocument.Parse(json);
        Dictionary<string, ClipInfo> clips = [];
        foreach (JsonProperty clip in document.RootElement.GetProperty("clips").EnumerateObject())
        {
            JsonElement value = clip.Value;
            List<SpritePoint>? anchors = value.TryGetProperty("anchor", out JsonElement anchor)
                ? anchor.EnumerateArray().Select(point => new SpritePoint(point[0].GetDouble(), point[1].GetDouble())).ToList()
                : null;
            List<int>? lowestRows = value.TryGetProperty("lowestRow", out JsonElement lowestRow)
                ? lowestRow.EnumerateArray().Select(row => row.GetInt32()).ToList()
                : null;
            clips[clip.Name] = new ClipInfo(value.GetProperty("frames").GetInt32(), anchors, lowestRows);
        }

        return new ClipCatalog(clips);
    }
}
