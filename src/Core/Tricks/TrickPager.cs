using Core.Menu;
using Core.Settings;

namespace Core.Tricks;

public class TrickPager
{
    private const int Planks = 3;

    private readonly Trick[][] _pages;

    private int _page;

    public TrickPager(MenuNavigation navigation, RondaSettings settings)
    {
        _pages = [.. Enum.GetValues<Trick>().OrderBy(trick => settings.TrickPrices[trick]).Chunk(Planks)];
        navigation.Changed += () =>
        {
            if (navigation.Tab == MenuTab.Tricks)
            {
                MoveTo(0);
            }
        };
    }

    public event Action? Changed;

    public IReadOnlyList<Trick> Shown => _pages[_page];

    public bool CanShowEarlier => _page > 0;

    public bool CanShowMore => _page < _pages.Length - 1;

    public void ShowEarlier()
    {
        MoveTo(_page - 1);
    }

    public void ShowMore()
    {
        MoveTo(_page + 1);
    }

    private void MoveTo(int page)
    {
        int allowed = Math.Clamp(page, 0, _pages.Length - 1);
        if (allowed != _page)
        {
            _page = allowed;
            Changed?.Invoke();
        }
    }
}
