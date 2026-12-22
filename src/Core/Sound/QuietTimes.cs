using Core.Hiding;
using Core.Interfaces;
using Core.Settings;

namespace Core.Sound;

public class QuietTimes(CurrentUserSettings user, FullscreenFinder fullscreen, IMicrophone microphone, RondaSettings settings, TimeProvider time)
{
    private readonly RecentAnswer _fullscreen = new(() => fullscreen.Find().Count > 0, settings.QuietRecheckAfter, time);
    private readonly RecentAnswer _inCall = new(() => microphone.IsInUse, settings.QuietRecheckAfter, time);

    public bool IsQuiet => (user.Value.QuietInFullscreen && _fullscreen.Value) || (user.Value.QuietDuringCalls && _inCall.Value);
}
