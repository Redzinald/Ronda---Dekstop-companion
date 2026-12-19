using System.Runtime.Versioning;
using System.Security;

using Microsoft.Win32;

using Core.Interfaces;

namespace Platform.Windows;

[SupportedOSPlatform("windows")]
public class WindowsMicrophone : IMicrophone
{
    private const string MicrophoneApps = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";

    public bool IsInUse
    {
        get
        {
            try
            {
                using RegistryKey? apps = Registry.CurrentUser.OpenSubKey(MicrophoneApps);
                if (apps is null)
                {
                    return false;
                }

                using RegistryKey? desktopApps = apps.OpenSubKey("NonPackaged");
                return AnyInUse(apps) || (desktopApps is not null && AnyInUse(desktopApps));
            }
            catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
            {
                return false;
            }
        }
    }

    private static bool AnyInUse(RegistryKey apps)
    {
        foreach (string name in apps.GetSubKeyNames())
        {
            using RegistryKey? app = apps.OpenSubKey(name);
            if (app?.GetValue("LastUsedTimeStart") is long start && start > 0 && app.GetValue("LastUsedTimeStop") is long stop && stop == 0)
            {
                return true;
            }
        }

        return false;
    }
}
