using Core.Pet;
using Core.WindowGrab;

namespace Core.Interfaces;

public interface IAppWindows
{
    IReadOnlyList<AppWindow> FrontToBack { get; }

    AppWindow? Find(nint id);

    bool MoveTo(nint id, Coordinates topLeft);
}
