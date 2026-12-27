using ECommerce_MVC.Data;
using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Controllers;

[Authorize(Roles = AppRoles.Customer)]
public class FavoritesController : BaseController
{
    private readonly ApplicationDbContext _context;
    private readonly ProductService _productService;

    public FavoritesController(ApplicationDbContext context, ProductService productService)
    {
        _context = context;
        _productService = productService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _productService.GetFavoritesAsync(User.GetUserId()));
    }

    [HttpPost]
    public async Task<IActionResult> Add(int productId, string? returnUrl)
    {
        string userId = User.GetUserId();
        bool productExists = await _context.Products.AnyAsync(p => p.ProductId == productId && p.IsActive);
        bool isAlreadyFavorite = await _context.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId);

        if (productExists && !isAlreadyFavorite)
        {
            _context.Favorites.Add(new Favorite { UserId = userId, ProductId = productId });
            await _context.SaveChangesAsync();
            ShowSuccess("Le produit a été ajouté à vos favoris.");
        }
        return RedirectToLocal(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int productId, string? returnUrl)
    {
        string userId = User.GetUserId();
        Favorite? favorite = await _context.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);

        if (favorite != null)
        {
            _context.Favorites.Remove(favorite);
            await _context.SaveChangesAsync();
            ShowSuccess("Le produit a été retiré de vos favoris.");
        }
        return RedirectToLocal(returnUrl);
    }
}
