using Cartly_MVC.Extensions;
using Cartly_MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cartly_MVC.ViewComponents;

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
