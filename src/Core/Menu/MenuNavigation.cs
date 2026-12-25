namespace Core.Menu;

public class MenuNavigation
{
    public MenuNavigation(PetMenu menu)
    {
        menu.Opened += () => Show(MenuTab.Care);
    }

    public MenuTab Tab { get; private set; } = MenuTab.Care;

    public ShopPage ShopPage { get; private set; } = ShopPage.Front;

    public bool ShowsShopFront => Tab == MenuTab.Shop && ShopPage == ShopPage.Front;

    public bool ShowsShopClothing => Tab == MenuTab.Shop && ShopPage == ShopPage.Clothing;

    public bool ShowsShopToys => Tab == MenuTab.Shop && ShopPage == ShopPage.Toys;

    public event Action? Changed;

    public void Show(MenuTab tab)
    {
        if (tab == MenuTab.Shop)
        {
            Show(ShopPage.Front);
        }
        else if (tab != Tab)
        {
            Tab = tab;
            Changed?.Invoke();
        }
    }

    public void Show(ShopPage page)
    {
        if (Tab != MenuTab.Shop || page != ShopPage)
        {
            Tab = MenuTab.Shop;
            ShopPage = page;
            Changed?.Invoke();
        }
    }
}
