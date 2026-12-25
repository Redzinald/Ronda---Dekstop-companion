using System.Runtime.Versioning;

using Core.Interfaces;

namespace Platform.Windows;

[SupportedOSPlatform("windows")]
public class WindowsEscapeKey : IEscapeKey
{
    public bool WasPressed()
    {
        return NativeMethods.GetAsyncKeyState(NativeMethods.VkEscape) != 0;
    }
}
