using System.Text.Json;

using Core.Animation;
using Core.Settings;
using Core.Sound;

namespace Tests.Sound;

public class SoundCatalogTests
{
    private static readonly string RealFile = Path.Combine(AppContext.BaseDirectory, "Sound", "sounds.json");
    private static readonly string RealAnimationFile = Path.Combine(AppContext.BaseDirectory, "Animation", "ronda_anim.json");

    private static readonly SoundCatalog Small = SoundCatalog.Parse("""
        {
          "files": { "yip": ["yip_1.wav", "yip_2.wav"], "hm": ["hm_1.wav"] },
          "clipEvents": {
            "pick_up": [{ "frame": 0, "sound": "yip" }],
            "head_tilt": [{ "frame": 1, "sound": "hm", "chance": 0.5 }]
          }
        }
        """);

    [Fact]
    public void ReadsEverySoundsVersions()
    {
        string[] expected = ["yip_1.wav", "yip_2.wav"];
        Assert.Equal(expected, Small.FilesOf("yip"));
    }

    [Fact]
    public void ReadsTheCueOnAClipsFrame()
    {
        Assert.Equal(new SoundCue(0, "yip", 1), Small.CueAt("pick_up", 0));
        Assert.Equal(new SoundCue(1, "hm", 0.5), Small.CueAt("head_tilt", 1));
    }

    [Fact]
    public void HasNoCueOnOtherFramesOrClips()
    {
        Assert.Null(Small.CueAt("pick_up", 1));
        Assert.Null(Small.CueAt("idle_loop", 0));
    }

    [Fact]
    public void EveryCueInTheRealFileIsOnAFrameItsClipHas()
    {
        SoundCatalog sounds = SoundCatalog.Parse(File.ReadAllText(RealFile));
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealAnimationFile));
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(RealFile));

        foreach (JsonProperty clip in document.RootElement.GetProperty("clipEvents").EnumerateObject())
        {
            foreach (JsonElement cue in clip.Value.EnumerateArray())
            {
                Assert.True(cue.GetProperty("frame").GetInt32() < clips.FramesOf(clip.Name), clip.Name);
                Assert.NotEmpty(sounds.FilesOf(cue.GetProperty("sound").GetString()!));
            }
        }
    }

    [Fact]
    public void CrunchesOnEveryBite()
    {
        SoundCatalog sounds = SoundCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(new SoundCue(2, "crunch"), sounds.CueAt(ClipNames.EatLoop, 2));
    }

    [Fact]
    public void EverySoundTheSettingsNameIsInTheRealFile()
    {
        SoundCatalog sounds = SoundCatalog.Parse(File.ReadAllText(RealFile));

        RondaSettings settings = new();
        foreach (string sound in settings.SoundCooldowns.Keys.Concat(settings.SoundLoudness.Keys).Append(SoundNames.Whine))
        {
            Assert.NotEmpty(sounds.FilesOf(sound));
        }
    }
}
