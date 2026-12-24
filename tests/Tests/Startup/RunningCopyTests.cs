using System.Security.AccessControl;
using System.Security.Principal;

using Core.Startup;

namespace Tests.Startup;

public class RunningCopyTests
{
    private static readonly string[] NoSwitch = [];
    private static readonly string[] WithSwitch = [RunningCopy.SecondCopySwitch];

    private readonly string _name = $"ronda-tests-{Guid.NewGuid():N}";

    [Fact]
    public void OnlyTheFirstCopyMayStart()
    {
        using RunningCopy first = new(_name, NoSwitch);
        using RunningCopy second = new(_name, NoSwitch);
        using RunningCopy third = new(_name, NoSwitch);

        Assert.True(first.MayStart);
        Assert.False(second.MayStart);
        Assert.False(third.MayStart);
    }

    [Fact]
    public void TheNextStartWorksOnceTheFirstHasClosed()
    {
        RunningCopy first = new(_name, NoSwitch);
        RunningCopy second = new(_name, NoSwitch);
        second.Dispose();
        first.Dispose();

        using RunningCopy next = new(_name, NoSwitch);

        Assert.True(next.MayStart);
    }

    [Fact]
    public void TheSwitchAllowsASecondCopyThatDoesNotSave()
    {
        using RunningCopy first = new(_name, NoSwitch);
        using RunningCopy second = new(_name, WithSwitch);

        Assert.True(second.MayStart);
        Assert.False(second.MaySave);
        Assert.True(first.MaySave);
    }

    [Fact]
    public void ASecondCopyDoesNotKeepTheRealOneFromStarting()
    {
        using RunningCopy second = new(_name, WithSwitch);
        using RunningCopy first = new(_name, NoSwitch);

        Assert.True(first.MayStart);
    }

    [Fact]
    public void MayNotStartNextToOneRunAsAdministrator()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        MutexSecurity security = new();
        security.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), MutexRights.FullControl, AccessControlType.Deny));
        using Mutex first = MutexAcl.Create(initiallyOwned: false, _name, out _, security);
        using RunningCopy second = new(_name, NoSwitch);

        Assert.False(second.MayStart);
    }
}
