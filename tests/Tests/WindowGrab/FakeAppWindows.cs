using Core.Interfaces;
using Core.Pet;
using Core.WindowGrab;

namespace Tests.WindowGrab;

public class FakeAppWindows : IAppWindows
{
    public List<AppWindow> FrontToBack { get; } = [];

    public List<Coordinates> Moves { get; } = [];

    public bool RefusesToMove { get; set; }

    IReadOnlyList<AppWindow> IAppWindows.FrontToBack => FrontToBack;

    public AppWindow? Find(nint id)
    {
        return FrontToBack.Find(window => window.Id == id);
    }

    public bool MoveTo(nint id, Coordinates topLeft)
    {
        if (RefusesToMove)
        {
            return false;
        }

        Moves.Add(topLeft);
        Change(id, window => window with { Left = topLeft.X, Top = topLeft.Y, Right = topLeft.X + window.Width, Bottom = topLeft.Y + window.Height });
        return true;
    }

    public void Change(nint id, Func<AppWindow, AppWindow> change)
    {
        int index = FrontToBack.FindIndex(window => window.Id == id);
        FrontToBack[index] = change(FrontToBack[index]);
    }
}
