using Core.Interfaces;
using Core.Settings;

namespace Core.Sound;

public class QuietTimes(CurrentUserSettings user, IForegroundApp foreground, IMicrophone microphone, RondaSettings settings, TimeProvider time)
{
    private readonly RecentAnswer _fullscreen = new(() => foreground.FullscreenMonitor is not null, settings.QuietRecheckAfter, time);
    private readonly RecentAnswer _inCall = new(() => microphone.IsInUse, settings.QuietRecheckAfter, time);

    public bool IsQuiet => (user.Value.QuietInFullscreen && _fullscreen.Value) || (user.Value.QuietDuringCalls && _inCall.Value);
}
