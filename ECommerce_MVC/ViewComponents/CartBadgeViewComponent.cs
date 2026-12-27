using ECommerce_MVC.Extensions;
using ECommerce_MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.ViewComponents;

// Affiche le nombre d'articles du panier dans la barre de navigation.
public class CartBadgeViewComponent : ViewComponent
{
    private readonly CartService _cartService;

    public CartBadgeViewComponent(CartService cartService)
    {
        _cartService = cartService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        return View(await _cartService.CountItemsAsync(UserClaimsPrincipal.GetUserId()));
    }
}
