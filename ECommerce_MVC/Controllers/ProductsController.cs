using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.Services;
using ECommerce_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.Controllers;

public class ProductsController : BaseController
{
    private readonly ProductService _productService;
    private readonly ReviewService _reviewService;

    public ProductsController(ProductService productService, ReviewService reviewService)
    {
        _productService = productService;
        _reviewService = reviewService;
    }

    // La recherche, les filtres, le tri et la pagination passent par les paramètres de l'URL.
    public async Task<IActionResult> Index(ProductFilterViewModel filter)
    {
        return View(await _productService.SearchAsync(filter));
    }

    public async Task<IActionResult> Details(int id)
    {
        string? userId = User.IsInRole(AppRoles.Customer) ? User.GetUserId() : null;
        ProductDetailsViewModel? model = await _productService.GetDetailsAsync(id, userId);
        if (model == null)
        {
            return NotFound();
        }

        if (userId != null)
        {
            model.CanReview = await _reviewService.CanReviewAsync(userId, id);
            Review? myReview = model.Reviews.FirstOrDefault(r => r.UserId == userId);
            model.ReviewForm = new ReviewFormViewModel
            {
                ProductId = id,
                Rating = myReview?.Rating ?? 0,
                Comment = myReview?.Comment
            };
        }
        return View(model);
    }

    [HttpPost, Authorize(Roles = AppRoles.Customer)]
    public async Task<IActionResult> AddReview([Bind(Prefix = "ReviewForm")] ReviewFormViewModel form)
    {
        if (ModelState.IsValid)
        {
            ShowMessage(await _reviewService.SaveAsync(User.GetUserId(), form.ProductId, form.Rating, form.Comment));
        }
        else
        {
            ShowError(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
        }
        return RedirectToAction(nameof(Details), new { id = form.ProductId });
    }
}
