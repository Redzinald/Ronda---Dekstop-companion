using Core.Interfaces;

namespace Core.Settings;

public class StartWithWindows(CurrentUserSettings user, IAutostart autostart)
{
    public void Apply()
    {
        if (user.Value.StartsWithWindows)
        {
            autostart.TurnOn();
        }
        else
        {
            autostart.TurnOff();
        }
    }

    public void Change(bool on)
    {
        user.Change(user.Value with { StartsWithWindows = on });
        Apply();
    }
}
