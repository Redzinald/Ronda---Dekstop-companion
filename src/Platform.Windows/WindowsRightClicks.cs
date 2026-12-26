using System.Runtime.Versioning;

using Core.Interfaces;

namespace Platform.Windows;

[SupportedOSPlatform("windows")]
public class WindowsRightClicks : IRightClicks
{
    private readonly NativeMethods.HookCallback _callback;
    private SynchronizationContext? _caller;
    private Action? _pressed;
    private nint _hook;
    private bool _ownsRelease;

    public WindowsRightClicks()
    {
        _callback = OnMouse;
    }

    public void KeepForHim(Action pressed)
    {
        _pressed = pressed;
        _caller = SynchronizationContext.Current;
        if (_hook == 0)
        {
            _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WhMouseLl, _callback, NativeMethods.GetModuleHandle(null), 0);
        }
    }

    public void LetThrough()
    {
        _pressed = null;
        if (!_ownsRelease)
        {
            Unhook();
        }
    }

    private nint OnMouse(int code, nint message, nint data)
    {
        if (code >= 0 && message == NativeMethods.WmRButtonDown && _pressed is { } pressed)
        {
            _ownsRelease = true;
            if (_caller is null)
            {
                pressed();
            }
            else
            {
                _caller.Post(_ => pressed(), null);
            }

            return 1;
        }

        if (code >= 0 && message == NativeMethods.WmRButtonUp && _ownsRelease)
        {
            _ownsRelease = false;
            if (_pressed is null)
            {
                Unhook();
            }

            return 1;
        }

        return NativeMethods.CallNextHookEx(0, code, message, data);
    }

    private void Unhook()
    {
        if (_hook != 0)
        {
            _ = NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = 0;
        }
    }
}
