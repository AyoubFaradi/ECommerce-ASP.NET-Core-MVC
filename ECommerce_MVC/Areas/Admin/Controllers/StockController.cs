using ECommerce_MVC.Data;
using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.Services;
using ECommerce_MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Areas.Admin.Controllers;

public class StockController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly StockService _stockService;

    public StockController(ApplicationDbContext context, StockService stockService)
    {
        _context = context;
        _stockService = stockService;
    }

    // level : "low" (stock faible), "out" (rupture) ou vide (tous les produits).
    public async Task<IActionResult> Index(string? search, string? level, int pageNumber = 1)
    {
        IQueryable<Product> products = _context.Products.AsNoTracking().Include(p => p.Category);

        if (!string.IsNullOrWhiteSpace(search))
        {
            products = products.Where(p => p.Name.Contains(search.Trim()));
        }
        if (level == "low")
        {
            products = products.Where(p => p.StockQuantity > 0 && p.StockQuantity <= p.LowStockThreshold);
        }
        else if (level == "out")
        {
            products = products.Where(p => p.StockQuantity == 0);
        }

        return View(new StockListViewModel
        {
            Search = search,
            Level = level,
            Products = await PagedList<Product>.CreateAsync(
                products.OrderBy(p => p.StockQuantity).ThenBy(p => p.Name), pageNumber, PageSize)
        });
    }

    // Historique complet des entrées et sorties.
    public async Task<IActionResult> History(int pageNumber = 1)
    {
        IQueryable<StockMovement> movements = _context.StockMovements.AsNoTracking()
            .Include(m => m.Product)
            .Include(m => m.Supplier)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.StockMovementId);

        return View(await PagedList<StockMovement>.CreateAsync(movements, pageNumber, PageSize));
    }

    public async Task<IActionResult> Move(int id)
    {
        var model = new StockMovementFormViewModel { ProductId = id };
        return await LoadDisplayDataAsync(model) ? View(model) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Move(StockMovementFormViewModel model)
    {
        if (!await LoadDisplayDataAsync(model))
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Un fournisseur n'a de sens que pour une entrée.
        int? supplierId = model.Type == StockMovementType.In ? model.SupplierId : null;
        ServiceResult result = await _stockService.RecordManualMovementAsync(
            model.ProductId, model.Type, model.Quantity, model.Reason.Trim(), supplierId, User.GetEmail());

        ShowMessage(result);
        return RedirectToAction(nameof(Move), new { id = model.ProductId });
    }

    private async Task<bool> LoadDisplayDataAsync(StockMovementFormViewModel model)
    {
        model.Product = await _context.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductId == model.ProductId);
        model.Suppliers = new SelectList(
            await _context.Suppliers.OrderBy(s => s.Name).ToListAsync(), "SupplierId", "Name");
        model.RecentMovements = await _context.StockMovements.AsNoTracking()
            .Include(m => m.Supplier)
            .Where(m => m.ProductId == model.ProductId)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.StockMovementId)
            .Take(10)
            .ToListAsync();

        return model.Product != null;
    }
}
