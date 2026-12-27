using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.Controllers;

[Authorize(Roles = AppRoles.Customer)]
public class CartController : BaseController
{
    private readonly CartService _cartService;

    public CartController(CartService cartService)
    {
        _cartService = cartService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _cartService.GetCartAsync(User.GetUserId()));
    }

    [HttpPost]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        ShowMessage(await _cartService.AddAsync(User.GetUserId(), productId, quantity));
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        ShowMessage(await _cartService.UpdateQuantityAsync(User.GetUserId(), productId, quantity));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int productId)
    {
        ShowMessage(await _cartService.RemoveAsync(User.GetUserId(), productId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ApplyPromotion(string? code)
    {
        ShowMessage(await _cartService.ApplyPromotionAsync(User.GetUserId(), code));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RemovePromotion()
    {
        await _cartService.RemovePromotionAsync(User.GetUserId());
        ShowSuccess("Le code promo a été retiré.");
        return RedirectToAction(nameof(Index));
    }
}
