using Avalonia.Threading;

using Core.Animation;
using Core.Interfaces;

namespace App.Services;

public class FrameTicker(ClipPlayer player, TickSchedule schedule, IPreciseTimer timer)
{
    public void Start(Action onFrame)
    {
        player.ClipReplaced += schedule.Restart;
        schedule.Restart();
        new Thread(() => Run(onFrame)) { IsBackground = true, Name = "Ronda frame ticker", Priority = ThreadPriority.AboveNormal }.Start();
    }

    private void Run(Action onFrame)
    {
        while (true)
        {
            if (schedule.TryTakeTick(out TimeSpan wait))
            {
                Dispatcher.UIThread.Invoke(() =>
                {
                    if (player.Tick())
                    {
                        onFrame();
                    }
                }, DispatcherPriority.Send);
            }
            else
            {
                timer.Wait(wait);
            }
        }
    }
}
