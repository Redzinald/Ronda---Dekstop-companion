using Core.Animation;
using Core.Interfaces;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Stats;

namespace Core.Rest;

public class Resting
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly PetMenu _menu;
    private readonly IIdleMonitor _idle;
    private readonly Meters _meters;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private bool _asked;
    private RestKind _kind;
    private bool _gettingUp;
    private long _lyingSince;
    private long _asleepSince;
    private long? _breakSince;
    private TimeSpan _breakFor;

    public Resting(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, PetMenu menu, IIdleMonitor idle, Meters meters, TimeProvider time, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _menu = menu;
        _idle = idle;
        _meters = meters;
        _time = time;
        _settings = settings;
        _random = random;

        _player.FrameStarted += Continue;
        _menu.Opened += GetUp;
        _pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                _asked = false;
            }
        };
    }

    private bool IsLying => _pet.State is PetState.Resting or PetState.Sleeping;

    private bool UserIsAway => _idle.IdleFor >= _settings.BoredAfter;

    private string SleepLoop => _settings.SleepWithZzz ? ClipNames.SleepLoopZzz : ClipNames.SleepLoop;

    private string SleepDream => _settings.SleepWithZzz ? ClipNames.SleepDreamZzz : ClipNames.SleepDream;

    public void Request()
    {
        if (_pet.State is PetState.Dragged or PetState.Falling || (IsLying && !_gettingUp))
        {
            return;
        }

        _asked = true;
    }

    public void Step()
    {
        if (_pet.State == PetState.Idle)
        {
            if (_asked)
            {
                LieDown(RestKind.Nap);
            }
            else if (!_menu.IsOpen && UserIsAway)
            {
                LieDown(RestKind.UntilInput);
            }
        }
        else if (IsLying && !_gettingUp)
        {
            if (_meters.IsCrashed && _kind != RestKind.Crash)
            {
                DozeOffAtOnce();
            }

            if (_kind == RestKind.UntilInput)
            {
                if (!UserIsAway)
                {
                    GetUp();
                }
            }
            else if (HasRestedEnough())
            {
                GetUpUnlessUserIsAway();
            }
        }
    }

    public void LieDownForAWhile()
    {
        if (_pet.State == PetState.Idle)
        {
            _breakFor = _settings.TiredLiesForMin + ((_settings.TiredLiesForMax - _settings.TiredLiesForMin) * _random.NextDouble());
            LieDown(RestKind.Break);
        }
    }

    public void Crash()
    {
        if (_pet.State == PetState.Idle)
        {
            LieDown(RestKind.Crash);
        }
    }

    private bool HasRestedEnough()
    {
        return _kind switch
        {
            RestKind.Crash => !_meters.IsCrashed,
            RestKind.Break => _breakSince is { } since && _time.GetElapsedTime(since) >= _breakFor,
            _ => _pet.State == PetState.Sleeping && _time.GetElapsedTime(_asleepSince) >= _settings.NapFor,
        };
    }

    private void LieDown(RestKind kind)
    {
        _kind = kind;
        _asked = false;
        _gettingUp = false;
        _breakSince = null;
        if (kind == RestKind.Crash)
        {
            _player.ReplaceNext([.. LookBackFirst(), ClipNames.LieDown, ClipNames.DozeOff], SleepLoop);
        }
        else
        {
            _player.ReplaceNext([.. LookBackFirst(), ClipNames.LieDown], ClipNames.RestLoop);
        }

        _pet.Handle(PetEvent.RestStarted);
    }

    private void DozeOffAtOnce()
    {
        _kind = RestKind.Crash;
        if (_pet.State == PetState.Sleeping)
        {
            return;
        }

        string[] lieDownFirst = _player.CurrentClip is ClipNames.LieDown or ClipNames.RestLoop ? [] : [.. LookBackFirst(), ClipNames.LieDown];
        _player.ReplaceNext([.. lieDownFirst, ClipNames.DozeOff], SleepLoop);
    }

    private void GetUpUnlessUserIsAway()
    {
        if (UserIsAway)
        {
            _kind = RestKind.UntilInput;
        }
        else
        {
            GetUp();
        }
    }

    private void GetUp()
    {
        if (!IsLying || _gettingUp || _meters.IsCrashed)
        {
            return;
        }

        if (_pet.State == PetState.Sleeping)
        {
            _gettingUp = true;
            _player.ReplaceNext([ClipNames.WakeUp], ClipNames.IdleLoop);
        }
        else if (_player.CurrentClip is ClipNames.LieDown or ClipNames.RestLoop)
        {
            _gettingUp = true;
            _player.ReplaceNext([ClipNames.GetUp], ClipNames.IdleLoop);
        }
        else
        {
            _player.ReplaceNext(LookBackFirst(), ClipNames.IdleLoop);
            _pet.Handle(PetEvent.RestDone);
        }
    }

    private string[] LookBackFirst()
    {
        return _player.CurrentClip is ClipNames.LookTurn or ClipNames.LookLoop or ClipNames.LookBlink ? [ClipNames.LookBack] : [];
    }

    private void Continue(string clip, int frame)
    {
        if (!IsLying)
        {
            return;
        }

        if (clip == ClipNames.LieDown && frame == 0)
        {
            _lyingSince = _time.GetTimestamp();
        }
        else if (clip == ClipNames.RestLoop && frame == 0)
        {
            _breakSince ??= _time.GetTimestamp();
        }
        else if (clip == ClipNames.DozeOff && frame == 0)
        {
            _asleepSince = _time.GetTimestamp();
            _pet.Handle(PetEvent.FellAsleep);
        }

        if (frame != _clips.FramesOf(clip) - 1)
        {
            return;
        }

        if (clip is ClipNames.GetUp or ClipNames.WakeUp)
        {
            _pet.Handle(PetEvent.RestDone);
        }
        else if (_gettingUp)
        {
            return;
        }
        else if (clip == ClipNames.RestLoop && _kind != RestKind.Break && _time.GetElapsedTime(_lyingSince) >= _settings.AsleepAfterLyingFor)
        {
            _player.ReplaceNext([ClipNames.DozeOff], SleepLoop);
        }
        else if (clip == SleepLoop && _random.NextDouble() < _settings.DreamChance)
        {
            _player.ReplaceNext([SleepDream], SleepLoop);
        }
    }
}
