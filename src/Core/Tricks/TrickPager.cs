using Core.Menu;

namespace Core.Tricks;

public class TrickPager
{
    private const int Planks = 3;

    private static readonly Trick[][] Pages = [.. Enum.GetValues<Trick>().Chunk(Planks)];

    private int _page;

    public TrickPager(MenuNavigation navigation)
    {
        navigation.Changed += () =>
        {
            if (navigation.Tab == MenuTab.Tricks)
            {
                MoveTo(0);
            }
        };
    }

    public event Action? Changed;

    public IReadOnlyList<Trick> Shown => Pages[_page];

    public bool CanShowEarlier => _page > 0;

    public bool CanShowMore => _page < Pages.Length - 1;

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
        int allowed = Math.Clamp(page, 0, Pages.Length - 1);
        if (allowed != _page)
        {
            _page = allowed;
            Changed?.Invoke();
        }
    }
}
