namespace Core.Sound;

public record SoundCue(int Frame, string Sound, double Chance = 1, double Loudness = 1, double? EverySec = null, double? QuietEverySec = null);
