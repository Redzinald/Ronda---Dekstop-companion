using Core.Settings;
using Core.Shop;

namespace Core.Tricks;

public class Teaching
{
    private readonly KnownTricks _known;
    private readonly Performing _performing;
    private readonly Bones _bones;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private DateTimeOffset _praisedUntil;

    public Teaching(KnownTricks known, Performing performing, Bones bones, TimeProvider time, RondaSettings settings)
    {
        _known = known;
        _performing = performing;
        _bones = bones;
        _time = time;
        _settings = settings;

        performing.Changed += PraiseWhenOver;
    }

    public event Action? Changed;

    public Trick? Learning { get; private set; }

    public Trick? Praised { get; private set; }

    public int PriceOf(Trick trick)
    {
        return _settings.TrickPrices[trick];
    }

    public bool TryTeach(Trick trick)
    {
        if (_known.Knows(trick) || !_performing.CanAsk || !_bones.TrySpend(PriceOf(trick)))
        {
            return false;
        }

        _known.Learn(trick);
        _performing.Request(trick);
        Learning = trick;
        Praised = null;
        Changed?.Invoke();
        return true;
    }

    public void Step()
    {
        if (Praised is not null && _time.GetUtcNow() >= _praisedUntil)
        {
            Praised = null;
            Changed?.Invoke();
        }
    }

    private void PraiseWhenOver()
    {
        if (Learning is not null && !_performing.IsBusy)
        {
            Praised = Learning;
            Learning = null;
            _praisedUntil = _time.GetUtcNow() + _settings.TrickPraiseFor;
            _performing.BarkHappily();
            Changed?.Invoke();
        }
    }
}
