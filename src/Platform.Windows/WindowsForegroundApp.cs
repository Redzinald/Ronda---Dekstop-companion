using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

using Core.Ground;
using Core.Hiding;
using Core.Interfaces;

namespace Platform.Windows;

[SupportedOSPlatform("windows")]
public class WindowsForegroundApp : IForegroundApp
{
    private const string StoreAppFrameClass = "ApplicationFrameWindow";
    private const string StoreAppContentClass = "Windows.UI.Core.CoreWindow";
    private static readonly string[] DesktopClasses = ["Progman", "WorkerW"];

    public IReadOnlyList<MonitorBounds> Monitors
    {
        get
        {
            List<MonitorBounds> monitors = [];
            _ = NativeMethods.EnumDisplayMonitors(0, 0, (nint _, nint _, ref NativeRect bounds, nint _) =>
            {
                monitors.Add(new MonitorBounds(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom));
                return true;
            }, 0);
            return monitors;
        }
    }

    public IReadOnlyList<ScreenWindow> WindowsFrontToBack
    {
        get
        {
            uint ownProcess = (uint)Environment.ProcessId;
            List<ScreenWindow> windows = [];
            _ = NativeMethods.EnumWindows((window, _) =>
            {
                int extended = NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle);
                uint process = ProcessOf(window);
                string className = ClassName(window);
                if (process != ownProcess && CanBeSeen(window, extended, className) && NativeMethods.GetWindowRect(window, out NativeRect rect))
                {
                    bool topmost = (extended & NativeMethods.WsExTopmost) != 0;
                    windows.Add(new ScreenWindow(rect.Left, rect.Top, rect.Right, rect.Bottom, topmost, NativeMethods.IsZoomed(window), (int)AppProcess(window, process, className)));
                }

                return true;
            }, 0);
            return windows;
        }
    }

    public bool IsPlayingSound(int processId)
    {
        string? program = ProgramPath(processId);
        try
        {
            using MMDeviceEnumerator enumerator = new();
            foreach (MMDevice speaker in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                using (speaker)
                {
                    if (PlaysOn(speaker, processId, program))
                    {
                        return true;
                    }
                }
            }
        }
        catch (COMException)
        {
        }

        return false;
    }

    private static bool PlaysOn(MMDevice speaker, int processId, string? program)
    {
        try
        {
            using SessionCollection sessions = speaker.AudioSessionManager.Sessions;
            for (int index = 0; index < sessions.Count; index++)
            {
                using AudioSessionControl session = sessions[index];
                if (session.State == AudioSessionState.AudioSessionStateActive && !session.IsSystemSoundsSession && IsSameApp((int)session.GetProcessID, processId, program))
                {
                    return true;
                }
            }
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException)
        {
        }

        return false;
    }

    private static bool IsSameApp(int sessionProcess, int processId, string? program)
    {
        return sessionProcess == processId || (program is not null && string.Equals(ProgramPath(sessionProcess), program, StringComparison.OrdinalIgnoreCase));
    }

    private static string? ProgramPath(int processId)
    {
        nint process = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, (uint)processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            char[] path = new char[1024];
            int length = path.Length;
            return NativeMethods.QueryFullProcessImageName(process, 0, path, ref length) ? new string(path, 0, length) : null;
        }
        finally
        {
            _ = NativeMethods.CloseHandle(process);
        }
    }

    private static uint AppProcess(nint window, uint process, string className)
    {
        if (className != StoreAppFrameClass)
        {
            return process;
        }

        nint content = NativeMethods.FindWindowEx(window, 0, StoreAppContentClass, null);
        return content == 0 ? process : ProcessOf(content);
    }

    private static uint ProcessOf(nint window)
    {
        _ = NativeMethods.GetWindowThreadProcessId(window, out uint process);
        return process;
    }

    private static bool CanBeSeen(nint window, int extended, string className)
    {
        return (extended & (NativeMethods.WsExToolWindow | NativeMethods.WsExTransparent)) == 0
            && NativeMethods.IsWindowVisible(window)
            && !NativeMethods.IsIconic(window)
            && !IsCloaked(window)
            && !DesktopClasses.Contains(className);
    }

    private static bool IsCloaked(nint window)
    {
        return NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0;
    }

    private static string ClassName(nint window)
    {
        char[] name = new char[64];
        int length = NativeMethods.GetClassName(window, name, name.Length);
        return new string(name, 0, length);
    }
}
