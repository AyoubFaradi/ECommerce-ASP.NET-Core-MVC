using ECommerce_MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.ViewComponents;

// Affiche les liens vers les catégories dans la barre de navigation.
public class CategoryMenuViewComponent : ViewComponent
{
    private readonly ProductService _productService;

    public CategoryMenuViewComponent(ProductService productService)
    {
        _productService = productService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        return View(await _productService.GetActiveCategoriesAsync());
    }
}
