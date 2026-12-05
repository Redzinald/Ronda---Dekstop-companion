using System.Runtime.InteropServices;

namespace Platform.Windows;

[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint
{
    public int X;
    public int Y;
}
