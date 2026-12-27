using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using ECommerce_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ReviewsController : AdminBaseController
{
    private readonly ApplicationDbContext _context;

    public ReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int pageNumber = 1)
    {
        IQueryable<Review> reviews = _context.Reviews.AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Product)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ReviewId);

        return View(await PagedList<Review>.CreateAsync(reviews, pageNumber, PageSize));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        Review? review = await _context.Reviews.FindAsync(id);
        if (review == null)
        {
            return NotFound();
        }

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();
        ShowSuccess("L'avis a été supprimé.");
        return RedirectToAction(nameof(Index));
    }
}
