using System.Text.Json;

namespace Core.Sound;

public class SoundCatalog(IReadOnlyDictionary<string, IReadOnlyList<string>> files, IReadOnlyDictionary<string, IReadOnlyList<SoundCue>> clipCues)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<string> FilesOf(string sound)
    {
        return files[sound];
    }

    public SoundCue? CueAt(string clip, int frame)
    {
        return clipCues.TryGetValue(clip, out IReadOnlyList<SoundCue>? cues) ? cues.FirstOrDefault(cue => cue.Frame == frame) : null;
    }

    public SoundCatalog With(IReadOnlyDictionary<string, IReadOnlyList<SoundCue>> moreCues)
    {
        return new SoundCatalog(files, clipCues.Concat(moreCues).ToDictionary());
    }

    public static SoundCatalog Parse(string json)
    {
        SoundsFile file = JsonSerializer.Deserialize<SoundsFile>(json, JsonOptions)!;
        return new SoundCatalog(file.Files, file.ClipEvents);
    }

    private sealed record SoundsFile(IReadOnlyDictionary<string, IReadOnlyList<string>> Files, IReadOnlyDictionary<string, IReadOnlyList<SoundCue>> ClipEvents);
}
