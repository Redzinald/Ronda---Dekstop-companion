using Core.Interfaces;

namespace Tests.Sound;

public class FakeMicrophone : IMicrophone
{
    private bool _isInUse;

    public int Asked { get; private set; }

    public bool IsInUse
    {
        get
        {
            Asked++;
            return _isInUse;
        }
        set => _isInUse = value;
    }
}
