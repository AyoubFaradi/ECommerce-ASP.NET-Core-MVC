using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class BrandsController : AdminBaseController
{
    private readonly ApplicationDbContext _context;

    public BrandsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, int pageNumber = 1)
    {
        IQueryable<Brand> brands = _context.Brands.AsNoTracking().Include(b => b.Products);
        if (!string.IsNullOrWhiteSpace(search))
        {
            brands = brands.Where(b => b.Name.Contains(search.Trim()));
        }

        ViewBag.Search = search;
        return View(await PagedList<Brand>.CreateAsync(brands.OrderBy(b => b.Name), pageNumber, PageSize));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new BrandFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(BrandFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var brand = new Brand();
        CopyForm(model, brand);
        _context.Brands.Add(brand);
        await _context.SaveChangesAsync();
        ShowSuccess("La marque a été ajoutée.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Brand? brand = await _context.Brands.FindAsync(id);
        if (brand == null)
        {
            return NotFound();
        }

        return View("Form", new BrandFormViewModel
        {
            BrandId = brand.BrandId,
            Name = brand.Name
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(BrandFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        Brand? brand = await _context.Brands.FindAsync(model.BrandId);
        if (brand == null)
        {
            return NotFound();
        }

        CopyForm(model, brand);
        await _context.SaveChangesAsync();
        ShowSuccess("La marque a été modifiée.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        Brand? brand = await _context.Brands.FindAsync(id);
        if (brand == null)
        {
            return NotFound();
        }
        if (await _context.Products.AnyAsync(p => p.BrandId == id))
        {
            ShowError("Cette marque est utilisée par des produits : elle ne peut pas être supprimée.");
            return RedirectToAction(nameof(Index));
        }

        _context.Brands.Remove(brand);
        await _context.SaveChangesAsync();
        ShowSuccess("La marque a été supprimée.");
        return RedirectToAction(nameof(Index));
    }

    private static void CopyForm(BrandFormViewModel model, Brand brand)
    {
        brand.Name = model.Name.Trim();
    }

    private async Task CheckUniqueAsync(BrandFormViewModel model)
    {
        bool isTaken = await _context.Brands
            .AnyAsync(b => b.Name == model.Name && b.BrandId != model.BrandId);
        if (isTaken)
        {
            ModelState.AddModelError(nameof(model.Name), "Une marque porte déjà ce nom.");
        }
    }
}
