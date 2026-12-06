using Avalonia.Threading;

using Core.Animation;
using Core.Settings;

namespace App.Services;

public class FrameTicker(ClipPlayer player, RondaSettings settings)
{
    private DispatcherTimer? _timer;

    public void Start(Action showFrame)
    {
        _timer = new DispatcherTimer { Interval = settings.FrameInterval };
        _timer.Tick += (_, _) =>
        {
            player.Tick();
            showFrame();
        };
        _timer.Start();
    }
}
