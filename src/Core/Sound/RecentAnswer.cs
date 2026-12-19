namespace Core.Sound;

public class RecentAnswer(Func<bool> ask, TimeSpan keepFor, TimeProvider time)
{
    private bool _answer;
    private long? _askedAt;

    public bool Value
    {
        get
        {
            if (_askedAt is not { } askedAt || time.GetElapsedTime(askedAt) >= keepFor)
            {
                _answer = ask();
                _askedAt = time.GetTimestamp();
            }

            return _answer;
        }
    }
}
