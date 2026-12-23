using System.Runtime.InteropServices;

namespace Platform.Windows;

[StructLayout(LayoutKind.Sequential)]
internal struct NativeLastInputInfo
{
    public uint Size;
    public uint TickCount;
}
