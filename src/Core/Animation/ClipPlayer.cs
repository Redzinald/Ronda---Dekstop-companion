using Core.Settings;

namespace Core.Animation;

public class ClipPlayer
{
    private readonly ClipCatalog _clips;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private string _loopClip = ClipNames.IdleLoop;
    private int _framesUntilBlink;
    private int _framesUntilFidget;
    private int _swingsUntilBlink;

    public ClipPlayer(ClipCatalog clips, RondaSettings settings, Random random)
    {
        _clips = clips;
        _settings = settings;
        _random = random;
        RestartCountdowns();
    }

    public string CurrentClip { get; private set; } = ClipNames.IdleLoop;

    public int CurrentFrame { get; private set; }

    public event Action<string, int>? FrameStarted;

    public void Play(string clip, string thenLoop)
    {
        CurrentClip = clip;
        CurrentFrame = 0;
        _loopClip = thenLoop;
        RestartCountdowns();
        FrameStarted?.Invoke(CurrentClip, CurrentFrame);
    }

    public void Tick()
    {
        if (_loopClip == ClipNames.IdleLoop)
        {
            _framesUntilBlink--;
            _framesUntilFidget--;
        }

        CurrentFrame++;
        if (CurrentFrame >= _clips.FramesOf(CurrentClip))
        {
            CurrentFrame = 0;
            CurrentClip = NextClip();
        }

        FrameStarted?.Invoke(CurrentClip, CurrentFrame);
    }

    private string NextClip()
    {
        return _loopClip switch
        {
            ClipNames.IdleLoop => NextIdleClip(),
            ClipNames.DraggedLoop => NextSwing(),
            _ => _loopClip,
        };
    }

    private string NextIdleClip()
    {
        if (_framesUntilFidget <= 0)
        {
            _framesUntilFidget = RandomFrames(_settings.FidgetEveryMin, _settings.FidgetEveryMax);
            return PickFidget();
        }

        if (_framesUntilBlink <= 0)
        {
            _framesUntilBlink = RandomFrames(_settings.BlinkEveryMin, _settings.BlinkEveryMax);
            return ClipNames.IdleBlink;
        }

        return ClipNames.IdleLoop;
    }

    private string NextSwing()
    {
        if (CurrentClip is ClipNames.DraggedLoop or ClipNames.DraggedBlink)
        {
            _swingsUntilBlink--;
        }

        if (_swingsUntilBlink > 0)
        {
            return ClipNames.DraggedLoop;
        }

        _swingsUntilBlink = RandomSwings();
        return ClipNames.DraggedBlink;
    }

    private void RestartCountdowns()
    {
        _framesUntilBlink = RandomFrames(_settings.BlinkEveryMin, _settings.BlinkEveryMax);
        _framesUntilFidget = RandomFrames(_settings.FidgetEveryMin, _settings.FidgetEveryMax);
        _swingsUntilBlink = RandomSwings();
    }

    private int RandomFrames(TimeSpan min, TimeSpan max)
    {
        int minFrames = (int)Math.Round(min / _settings.FrameInterval);
        int maxFrames = (int)Math.Round(max / _settings.FrameInterval);
        return _random.Next(minFrames, maxFrames + 1);
    }

    private int RandomSwings()
    {
        return _random.Next(_settings.DraggedBlinkEverySwingsMin, _settings.DraggedBlinkEverySwingsMax + 1);
    }

    private string PickFidget()
    {
        int roll = _random.Next(_settings.FidgetWeights.Values.Sum());
        foreach ((string clip, int weight) in _settings.FidgetWeights)
        {
            if (roll < weight)
            {
                return clip;
            }

            roll -= weight;
        }

        return ClipNames.IdleLoop;
    }
}
