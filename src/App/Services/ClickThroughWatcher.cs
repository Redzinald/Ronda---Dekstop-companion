using Avalonia.Controls;
using Avalonia.Threading;

using App.Extensions;

using Core.Animation;
using Core.DragAndDrop;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace App.Services;

public class ClickThroughWatcher(IMouseCursor cursor, IClickThrough clickThrough, GrabAndDrop grabAndDrop, Turning turning, ClipPlayer player, SpriteLoader sprites, RondaSettings settings)
{
    private DispatcherTimer? _timer;

    public void Start(Window window)
    {
        nint? handle = window.TryGetPlatformHandle()?.Handle;
        if (handle is null)
        {
            return;
        }

        _timer = new DispatcherTimer { Interval = settings.CursorCheckInterval };
        _timer.Tick += (_, _) => Check(window, handle.Value);
        _timer.Start();
    }

    private void Check(Window window, nint handle)
    {
        Coordinates? position = cursor.GetPosition();
        if (position is null)
        {
            return;
        }

        BodyShape body = sprites.ShapeOf(player.CurrentClip, player.CurrentFrame);
        bool catches = body.CatchesMouse(position, window.Position.ToCoordinates(), window.Dimensions(), turning.Facing, grabAndDrop.IsPressed);
        clickThrough.LetClicksThrough(handle, !catches);
    }
}
