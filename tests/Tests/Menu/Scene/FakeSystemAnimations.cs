using Core.Interfaces;

namespace Tests.Menu.Scene;

public class FakeSystemAnimations : ISystemAnimations
{
    public bool AreOn { get; set; } = true;
}
