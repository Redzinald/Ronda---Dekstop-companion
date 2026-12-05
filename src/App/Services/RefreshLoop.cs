using Avalonia.Threading;

using Core.Abstractions;

namespace App.Services;

public class RefreshLoop(IScreenRefresh screenRefresh)
{
    private Func<bool>? _onRefresh;

    public void Run(Func<bool> onRefresh)
    {
        bool alreadyRunning = _onRefresh is not null;
        _onRefresh = onRefresh;
        if (!alreadyRunning)
        {
            new Thread(Loop) { IsBackground = true, Name = "Ronda refresh loop" }.Start();
        }
    }

    private void Loop()
    {
        bool keepGoing = true;
        while (keepGoing)
        {
            screenRefresh.WaitForNextRefresh();
            keepGoing = Dispatcher.UIThread.Invoke(RefreshOnUiThread);
        }
    }

    private bool RefreshOnUiThread()
    {
        if (_onRefresh is not null && _onRefresh())
        {
            return true;
        }

        _onRefresh = null;
        return false;
    }
}
