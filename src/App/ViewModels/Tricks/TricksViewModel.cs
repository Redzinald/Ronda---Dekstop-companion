using App.Services;

using Core.Menu;
using Core.Stats;
using Core.Tricks;

namespace App.ViewModels.Tricks;

public class TricksViewModel
{
    public TricksViewModel(TrickBoard board, TrickPhotos photos, Meters meters, PetMenu menu)
    {
        Tricks = [.. Enum.GetValues<Trick>().Select(trick => new TrickViewModel(trick, board, photos.Of(trick)))];

        board.Changed += Refresh;
        meters.Changed += Refresh;
        menu.Opened += Refresh;
    }

    public IReadOnlyList<TrickViewModel> Tricks { get; }

    private void Refresh()
    {
        foreach (TrickViewModel trick in Tricks)
        {
            trick.Refresh();
        }
    }
}
