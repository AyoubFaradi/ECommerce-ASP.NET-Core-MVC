using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class PromotionsController : AdminBaseController
{
    private readonly ApplicationDbContext _context;

    public PromotionsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, int pageNumber = 1)
    {
        IQueryable<Promotion> promotions = _context.Promotions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            promotions = promotions.Where(p => p.Code.Contains(search.Trim()));
        }

        ViewBag.Search = search;
        return View(await PagedList<Promotion>.CreateAsync(promotions.OrderByDescending(p => p.EndDate), pageNumber, PageSize));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new PromotionFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(PromotionFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var promotion = new Promotion();
        CopyForm(model, promotion);
        _context.Promotions.Add(promotion);
        await _context.SaveChangesAsync();
        ShowSuccess("Le code promo a été ajouté.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Promotion? promotion = await _context.Promotions.FindAsync(id);
        if (promotion == null)
        {
            return NotFound();
        }

        return View("Form", new PromotionFormViewModel
        {
            PromotionId = promotion.PromotionId,
            Code = promotion.Code,
            DiscountType = promotion.DiscountType,
            DiscountValue = promotion.DiscountValue,
            StartDate = promotion.StartDate,
            EndDate = promotion.EndDate,
            IsActive = promotion.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(PromotionFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        Promotion? promotion = await _context.Promotions.FindAsync(model.PromotionId);
        if (promotion == null)
        {
            return NotFound();
        }

        CopyForm(model, promotion);
        await _context.SaveChangesAsync();
        ShowSuccess("Le code promo a été modifié.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        Promotion? promotion = await _context.Promotions.FindAsync(id);
        if (promotion == null)
        {
            return NotFound();
        }
        if (await _context.Orders.AnyAsync(o => o.PromotionId == id))
        {
            ShowError("Ce code a été utilisé dans des commandes : désactivez-le au lieu de le supprimer.");
            return RedirectToAction(nameof(Index));
        }

        _context.Promotions.Remove(promotion);
        await _context.SaveChangesAsync();
        ShowSuccess("Le code promo a été supprimé.");
        return RedirectToAction(nameof(Index));
    }

    private static void CopyForm(PromotionFormViewModel model, Promotion promotion)
    {
        promotion.Code = model.Code.Trim().ToUpperInvariant();
        promotion.DiscountType = model.DiscountType;
        promotion.DiscountValue = model.DiscountValue;
        promotion.StartDate = model.StartDate;
        promotion.EndDate = model.EndDate;
        promotion.IsActive = model.IsActive;
    }

    private async Task CheckUniqueAsync(PromotionFormViewModel model)
    {
        bool isTaken = await _context.Promotions
            .AnyAsync(p => p.Code == model.Code && p.PromotionId != model.PromotionId);
        if (isTaken)
        {
            ModelState.AddModelError(nameof(model.Code), "Ce code existe déjà.");
        }
    }
}
