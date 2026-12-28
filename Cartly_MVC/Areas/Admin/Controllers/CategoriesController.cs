using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class CategoriesController : AdminBaseController
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, int pageNumber = 1)
    {
        IQueryable<Category> categories = _context.Categories.AsNoTracking().Include(c => c.Products);
        if (!string.IsNullOrWhiteSpace(search))
        {
            categories = categories.Where(c => c.Name.Contains(search.Trim()));
        }

        ViewBag.Search = search;
        return View(await PagedList<Category>.CreateAsync(categories.OrderBy(c => c.Name), pageNumber, PageSize));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var category = new Category();
        CopyForm(model, category);
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        ShowSuccess("La catégorie a été ajoutée.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Category? category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        return View("Form", new CategoryFormViewModel
        {
            CategoryId = category.CategoryId,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(CategoryFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        Category? category = await _context.Categories.FindAsync(model.CategoryId);
        if (category == null)
        {
            return NotFound();
        }

        CopyForm(model, category);
        await _context.SaveChangesAsync();
        ShowSuccess("La catégorie a été modifiée.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        Category? category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }
        if (await _context.Products.AnyAsync(p => p.CategoryId == id))
        {
            ShowError("Cette catégorie contient des produits : déplacez-les ou désactivez la catégorie.");
            return RedirectToAction(nameof(Index));
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        ShowSuccess("La catégorie a été supprimée.");
        return RedirectToAction(nameof(Index));
    }

    private static void CopyForm(CategoryFormViewModel model, Category category)
    {
        category.Name = model.Name.Trim();
        category.Description = model.Description?.Trim();
        category.IsActive = model.IsActive;
    }

    private async Task CheckUniqueAsync(CategoryFormViewModel model)
    {
        bool isTaken = await _context.Categories
            .AnyAsync(c => c.Name == model.Name && c.CategoryId != model.CategoryId);
        if (isTaken)
        {
            ModelState.AddModelError(nameof(model.Name), "Une catégorie porte déjà ce nom.");
        }
    }
}
