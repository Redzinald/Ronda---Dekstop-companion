namespace Platform.Windows;

internal delegate bool MonitorEnumCallback(nint monitor, nint deviceContext, ref NativeRect bounds, nint parameter);
