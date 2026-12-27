using ECommerce_MVC.Services;
using ECommerce_MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.Controllers;

public class HomeController : Controller
{
    private readonly ProductService _productService;
    private readonly PromotionService _promotionService;

    public HomeController(ProductService productService, PromotionService promotionService)
    {
        _productService = productService;
        _promotionService = promotionService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Categories = await _productService.GetActiveCategoriesAsync(),
            PopularProducts = await _productService.GetPopularAsync(4),
            NewProducts = await _productService.GetNewestAsync(4),
            Promotions = await _promotionService.GetCurrentAsync()
        };
        return View(model);
    }

    public IActionResult About() => View();

    public IActionResult Contact() => View();

    // Page affichée en production quand une exception n'a pas été traitée (l'erreur est journalisée).
    [IgnoreAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error() => View("StatusPage", 500);

    [IgnoreAntiforgeryToken]
    public IActionResult StatusPage(int id) => View(id);
}
