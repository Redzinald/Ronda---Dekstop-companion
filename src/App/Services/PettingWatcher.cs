using Avalonia.Threading;

using Core.Interfaces;
using Core.Pet;
using Core.Petting;
using Core.Settings;

namespace App.Services;

public class PettingWatcher(CursorPetting petting, IMouseCursor cursor, RondaSettings settings)
{
    public void Watch(Func<Coordinates> dog, Func<DogWindowDimensions> window)
    {
        DispatcherTimer timer = new() { Interval = settings.CursorCheckInterval };
        timer.Tick += (_, _) =>
        {
            Coordinates? position = cursor.GetPosition();
            if (position is not null)
            {
                petting.CursorAt(position, dog(), window());
            }
        };
        timer.Start();
    }
}
