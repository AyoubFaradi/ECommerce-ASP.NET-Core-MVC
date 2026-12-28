using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class SuppliersController : AdminBaseController
{
    private readonly ApplicationDbContext _context;

    public SuppliersController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, int pageNumber = 1)
    {
        IQueryable<Supplier> suppliers = _context.Suppliers.AsNoTracking().Include(s => s.ProductSuppliers);
        if (!string.IsNullOrWhiteSpace(search))
        {
            suppliers = suppliers.Where(s => s.Name.Contains(search.Trim()));
        }

        ViewBag.Search = search;
        return View(await PagedList<Supplier>.CreateAsync(suppliers.OrderBy(s => s.Name), pageNumber, PageSize));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new SupplierFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(SupplierFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var supplier = new Supplier();
        CopyForm(model, supplier);
        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();
        ShowSuccess("Le fournisseur a été ajouté.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Supplier? supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null)
        {
            return NotFound();
        }

        return View("Form", new SupplierFormViewModel
        {
            SupplierId = supplier.SupplierId,
            Name = supplier.Name,
            Email = supplier.Email,
            Phone = supplier.Phone,
            Address = supplier.Address
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(SupplierFormViewModel model)
    {
        await CheckUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        Supplier? supplier = await _context.Suppliers.FindAsync(model.SupplierId);
        if (supplier == null)
        {
            return NotFound();
        }

        CopyForm(model, supplier);
        await _context.SaveChangesAsync();
        ShowSuccess("Le fournisseur a été modifié.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        Supplier? supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null)
        {
            return NotFound();
        }
        if (await _context.ProductSuppliers.AnyAsync(ps => ps.SupplierId == id))
        {
            ShowError("Ce fournisseur est lié à des produits : retirez-le de ces produits avant de le supprimer.");
            return RedirectToAction(nameof(Index));
        }

        _context.Suppliers.Remove(supplier);
        await _context.SaveChangesAsync();
        ShowSuccess("Le fournisseur a été supprimé.");
        return RedirectToAction(nameof(Index));
    }

    private static void CopyForm(SupplierFormViewModel model, Supplier supplier)
    {
        supplier.Name = model.Name.Trim();
        supplier.Email = model.Email?.Trim();
        supplier.Phone = model.Phone?.Trim();
        supplier.Address = model.Address?.Trim();
    }

    private async Task CheckUniqueAsync(SupplierFormViewModel model)
    {
        bool isTaken = await _context.Suppliers
            .AnyAsync(s => s.Name == model.Name && s.SupplierId != model.SupplierId);
        if (isTaken)
        {
            ModelState.AddModelError(nameof(model.Name), "Un fournisseur porte déjà ce nom.");
        }
    }
}
