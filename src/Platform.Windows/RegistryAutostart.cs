using System.Runtime.Versioning;
using System.Security;

using Microsoft.Win32;

using Core.Interfaces;

namespace Platform.Windows;

[SupportedOSPlatform("windows")]
public class RegistryAutostart : IAutostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Ronda";

    public void TurnOn()
    {
        if (Environment.ProcessPath is { } exe)
        {
            Write(key => key.SetValue(ValueName, $"\"{exe}\""));
        }
    }

    public void TurnOff()
    {
        Write(key => key.DeleteValue(ValueName, throwOnMissingValue: false));
    }

    private static void Write(Action<RegistryKey> change)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
            change(key);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException)
        {
        }
    }
}
