using Core.Settings;
using Core.Shop;

namespace Core.Tricks;

public class Teaching
{
    private readonly KnownTricks _known;
    private readonly Performing _performing;
    private readonly Bones _bones;
    private readonly TeachChance _chance;
    private readonly Random _random;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private DateTimeOffset _praisedUntil;

    public Teaching(KnownTricks known, Performing performing, Bones bones, TeachChance chance, TimeProvider time, RondaSettings settings, Random random)
    {
        _known = known;
        _performing = performing;
        _bones = bones;
        _chance = chance;
        _random = random;
        _time = time;
        _settings = settings;

        performing.Changed += EndWhenOver;
    }

    public event Action? Changed;

    public Trick? Learning { get; private set; }

    public Trick? Praised { get; private set; }

    public int PriceOf(Trick trick)
    {
        return _settings.TrickPrices[trick];
    }

    public int ChancePercentOf(Trick trick)
    {
        return _chance.PercentFor(trick);
    }

    public bool TryTeach(Trick trick)
    {
        if (_known.Knows(trick) || !_performing.CanAsk || !_bones.TrySpend(PriceOf(trick)))
        {
            return false;
        }

        bool isLearned = _random.NextDouble() * 100 < ChancePercentOf(trick);
        if (isLearned)
        {
            _known.Learn(trick);
        }
        else
        {
            _known.FailAt(trick);
        }

        _performing.Try(new Lesson(trick, isLearned));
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

    private void EndWhenOver()
    {
        if (Learning is { } trick && !_performing.IsBusy)
        {
            Learning = null;
            if (_known.Knows(trick))
            {
                Praised = trick;
                _praisedUntil = _time.GetUtcNow() + _settings.TrickPraiseFor;
            }

            Changed?.Invoke();
        }
    }
}
