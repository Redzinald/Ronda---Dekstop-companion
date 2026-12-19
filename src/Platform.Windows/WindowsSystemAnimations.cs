using Core.Interfaces;

namespace Platform.Windows;

public class WindowsSystemAnimations : ISystemAnimations
{
    public bool AreOn => !OperatingSystem.IsWindows()
        || !NativeMethods.SystemParametersInfo(NativeMethods.SpiGetClientAreaAnimation, 0, out bool on, 0)
        || on;
}
