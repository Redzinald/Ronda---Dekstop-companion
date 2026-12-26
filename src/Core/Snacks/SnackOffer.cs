using Core.Animation;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;
using Core.Tricks;

namespace Core.Snacks;

public class SnackOffer
{
    private readonly Snacking _snacking;
    private readonly SnackStock _stock;
    private readonly IRightClicks _rightClicks;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private Trick? _forTrick;
    private long _openedAt;
    private long? _onHimSince;
    private long? _closedAt;

    public SnackOffer(PetStateMachine pet, ClipPlayer player, Performing performing, Snacking snacking, SnackStock stock, Biscuit biscuit, FullscreenHiding hiding, IRightClicks rightClicks, TimeProvider time, RondaSettings settings)
    {
        _snacking = snacking;
        _stock = stock;
        _rightClicks = rightClicks;
        _time = time;
        _settings = settings;

        performing.Finished += OfferFor;
        performing.Changed += () =>
        {
            if (performing.IsBusy)
            {
                Close();
            }
        };
        snacking.Asked += GiveItForTheTrick;
        biscuit.Changed += () =>
        {
            if (biscuit.IsOut)
            {
                Vanish();
            }
        };
        hiding.Changed += VanishUnderFullscreen;
        player.Ticked += CloseWhenDue;
        pet.Entered += CloseUnlessHeCanStillHaveIt;
    }

    public event Action? Changed;

    public bool IsOpen => _forTrick is not null;

    public void Accept()
    {
        if (IsOpen)
        {
            _snacking.Request();
        }
    }

    public int? Follow(bool cursorIsOnHim)
    {
        if (_closedAt is { } closedAt)
        {
            int going = FramesSince(closedAt, SpriteFacts.SnackHintFps);
            if (going < SpriteFacts.SnackHintGoFrames)
            {
                return SpriteFacts.SnackHintComeFrames + SpriteFacts.SnackHintLoopFrames + going;
            }

            _closedAt = null;
        }

        if (!IsOpen)
        {
            return null;
        }

        int coming = FramesSince(_openedAt, SpriteFacts.SnackHintFps);
        if (coming < SpriteFacts.SnackHintComeFrames)
        {
            return coming;
        }

        if (!cursorIsOnHim)
        {
            _onHimSince = null;
            return SpriteFacts.SnackHintComeFrames;
        }

        _onHimSince ??= _time.GetTimestamp();
        return SpriteFacts.SnackHintComeFrames + (FramesSince(_onHimSince.Value, SpriteFacts.Fps) % SpriteFacts.SnackHintLoopFrames);
    }

    private void OfferFor(Trick trick)
    {
        if (_snacking.IsAsked)
        {
            _snacking.MakeItTheTreatFor(trick);
        }
        else if (!_stock.IsEmpty && !_snacking.IsFullscreenOn)
        {
            _forTrick = trick;
            _openedAt = _time.GetTimestamp();
            _onHimSince = null;
            _closedAt = null;
            _rightClicks.KeepForHim(Accept);
            Changed?.Invoke();
        }
    }

    private void GiveItForTheTrick()
    {
        if (_forTrick is { } trick)
        {
            _snacking.MakeItTheTreatFor(trick);
            Close();
        }
    }

    private void CloseWhenDue()
    {
        VanishUnderFullscreen();
        if (IsOpen && _time.GetElapsedTime(_openedAt) >= _settings.SnackOfferFor)
        {
            Close();
        }
    }

    private void CloseUnlessHeCanStillHaveIt(PetState state)
    {
        if (state == PetState.Dragged)
        {
            Vanish();
        }
        else if (state is not (PetState.Idle or PetState.Walk or PetState.DoingTrick or PetState.WithBowl))
        {
            Close();
        }
    }

    private void VanishUnderFullscreen()
    {
        if ((IsOpen || _closedAt is not null) && _snacking.IsFullscreenOn)
        {
            Vanish();
        }
    }

    private void Close()
    {
        if (IsOpen)
        {
            _forTrick = null;
            _closedAt = _time.GetTimestamp();
            _rightClicks.LetThrough();
            Changed?.Invoke();
        }
    }

    private void Vanish()
    {
        if (IsOpen || _closedAt is not null)
        {
            _forTrick = null;
            _closedAt = null;
            _rightClicks.LetThrough();
            Changed?.Invoke();
        }
    }

    private int FramesSince(long timestamp, double fps)
    {
        return (int)(_time.GetElapsedTime(timestamp).TotalSeconds * fps);
    }
}
