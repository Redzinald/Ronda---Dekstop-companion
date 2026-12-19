namespace Core.Menu;

public class MenuNavigation
{
    public MenuNavigation(PetMenu menu)
    {
        menu.Opened += () => Show(MenuTab.Interactives);
    }

    public MenuTab Tab { get; private set; } = MenuTab.Interactives;

    public OptionsPage OptionsPage { get; private set; } = OptionsPage.Sound;

    public event Action? Changed;

    public void Show(MenuTab tab)
    {
        if (tab != Tab)
        {
            Tab = tab;
            Changed?.Invoke();
        }
    }

    public void Show(OptionsPage page)
    {
        if (page != OptionsPage)
        {
            OptionsPage = page;
            Changed?.Invoke();
        }
    }
}
