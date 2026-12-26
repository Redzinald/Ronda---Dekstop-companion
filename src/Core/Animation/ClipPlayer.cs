using Core.Chance;
using Core.Settings;

namespace Core.Animation;

public class ClipPlayer
{
    private readonly ClipCatalog _clips;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private readonly Queue<string> _upNext = [];
    private string _loopClip = ClipNames.IdleLoop;
    private IReadOnlySet<int>? _endAfterFrames;
    private int _ticksLeftOnFrame;
    private int _ticksUntilBlink;
    private int _ticksUntilFidget;
    private int _swingsUntilBlink;
    private int _sleepyFidgets;

    public ClipPlayer(ClipCatalog clips, RondaSettings settings, Random random)
    {
        _clips = clips;
        _settings = settings;
        _random = random;
        _ticksLeftOnFrame = TicksPerFrame(CurrentClip);
        RestartCountdowns();
    }

    public string CurrentClip { get; private set; } = ClipNames.IdleLoop;

    public int CurrentFrame { get; private set; }

    public bool IsSleepy { get; set; }

    public bool IsHappy { get; set; }

    public bool IsIdling => CurrentClip is ClipNames.IdleLoop or ClipNames.IdleBlink;

    public IReadOnlyList<string> LookBackFirst => CurrentClip is ClipNames.LookTurn or ClipNames.LookLoop or ClipNames.LookBlink ? [ClipNames.LookBack] : [];

    public event Action<string, int>? FrameStarted;

    public event Action? ClipReplaced;

    public event Action? LoopSwapped;

    public event Action? Ticked;

    public void Play(string clip, string thenLoop, int fromFrame = 0)
    {
        CurrentClip = clip;
        CurrentFrame = fromFrame;
        _ticksLeftOnFrame = TicksPerFrame(clip);
        _loopClip = thenLoop;
        _upNext.Clear();
        _endAfterFrames = null;
        RestartCountdowns();
        ClipReplaced?.Invoke();
        FrameStarted?.Invoke(CurrentClip, CurrentFrame);
    }

    public void PlayNext(IEnumerable<string> clips)
    {
        foreach (string clip in clips)
        {
            _upNext.Enqueue(clip);
        }
    }

    public void ReplaceNext(IEnumerable<string> clips)
    {
        _upNext.Clear();
        PlayNext(clips);
    }

    public void ReplaceNext(IEnumerable<string> clips, string thenLoop)
    {
        ReplaceNext(clips);
        _loopClip = thenLoop;
    }

    public void SwapLoop(string clip)
    {
        CurrentClip = clip;
        _loopClip = clip;
        LoopSwapped?.Invoke();
    }

    public void EndAfterAnyOf(IReadOnlySet<int> frames)
    {
        _endAfterFrames = frames;
    }

    public bool Tick()
    {
        bool startedAFrame = Advance();
        Ticked?.Invoke();
        return startedAFrame;
    }

    private bool Advance()
    {
        if (_upNext.Count == 0)
        {
            if (_loopClip is ClipNames.IdleLoop or ClipNames.LookLoop)
            {
                _ticksUntilBlink--;
            }

            if (_loopClip == ClipNames.IdleLoop)
            {
                _ticksUntilFidget--;
            }
        }

        _ticksLeftOnFrame--;
        if (_ticksLeftOnFrame > 0)
        {
            return false;
        }

        bool endsEarly = _endAfterFrames?.Contains(CurrentFrame) == true;
        CurrentFrame++;
        if (endsEarly || CurrentFrame >= _clips.FramesOf(CurrentClip))
        {
            CurrentFrame = 0;
            CurrentClip = NextClip();
            _endAfterFrames = null;
        }

        _ticksLeftOnFrame = TicksPerFrame(CurrentClip);
        FrameStarted?.Invoke(CurrentClip, CurrentFrame);
        return true;
    }

    private string NextClip()
    {
        if (_upNext.TryDequeue(out string? next))
        {
            return next;
        }

        return _loopClip switch
        {
            ClipNames.IdleLoop => NextIdleClip(),
            ClipNames.DraggedLoop => NextSwing(),
            ClipNames.LookLoop => NextLookClip(),
            _ => _loopClip,
        };
    }

    private string NextIdleClip()
    {
        if (_ticksUntilFidget <= 0)
        {
            _ticksUntilFidget = RandomTicks(_settings.FidgetEveryMin, _settings.FidgetEveryMax);
            return PickFidget();
        }

        return BlinkIsDue() ? ClipNames.IdleBlink : ClipNames.IdleLoop;
    }

    private string NextLookClip()
    {
        return BlinkIsDue() ? ClipNames.LookBlink : ClipNames.LookLoop;
    }

    private bool BlinkIsDue()
    {
        if (_ticksUntilBlink > 0)
        {
            return false;
        }

        _ticksUntilBlink = RandomTicks(_settings.BlinkEveryMin, _settings.BlinkEveryMax);
        return true;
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
        _ticksUntilBlink = RandomTicks(_settings.BlinkEveryMin, _settings.BlinkEveryMax);
        _ticksUntilFidget = RandomTicks(_settings.FidgetEveryMin, _settings.FidgetEveryMax);
        _swingsUntilBlink = RandomSwings();
    }

    private int TicksPerFrame(string clip)
    {
        return Math.Max(1, (int)Math.Round(_clips.FrameDurationOf(clip) / _settings.TickInterval));
    }

    private int RandomTicks(TimeSpan min, TimeSpan max)
    {
        int minTicks = (int)Math.Round(min / _settings.TickInterval);
        int maxTicks = (int)Math.Round(max / _settings.TickInterval);
        return _random.Next(minTicks, maxTicks + 1);
    }

    private int RandomSwings()
    {
        return _random.Next(_settings.DraggedBlinkEverySwingsMin, _settings.DraggedBlinkEverySwingsMax + 1);
    }

    private string PickFidget()
    {
        _sleepyFidgets = IsSleepy ? _sleepyFidgets + 1 : 0;
        if (IsSleepy && _sleepyFidgets % _settings.TiredYawnEveryFidgets == 0)
        {
            return ClipNames.Yawn;
        }

        List<KeyValuePair<string, int>> fidgets = [.. _settings.FidgetWeights.Where(each => !IsSleepy || each.Key != ClipNames.Yawn)];
        if (IsHappy && !IsSleepy)
        {
            fidgets.AddRange(_settings.HappyFidgetWeights);
        }

        return _random.PickWeighted(fidgets, ClipNames.IdleLoop);
    }
}
