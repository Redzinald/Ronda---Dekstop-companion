using Avalonia.Controls;
using Avalonia.Threading;

using App.Extensions;

using Core.Abstractions;
using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace App.Services;

public class ClickThroughWatcher(IMouseCursor cursor, IClickThrough clickThrough, Drag drag, Turning turning, Fall fall, SpriteLoader sprites, RondaSettings settings)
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

        BodyShape body = sprites.ShapeOf(ClipChooser.For(drag.IsActive, fall.IsFalling));
        bool catches = body.CatchesMouse(position, window.Position.ToCoordinates(), window.DimensionsAt(window.RenderScaling), turning.Facing, drag.IsActive);
        clickThrough.LetClicksThrough(handle, !catches);
    }
}
