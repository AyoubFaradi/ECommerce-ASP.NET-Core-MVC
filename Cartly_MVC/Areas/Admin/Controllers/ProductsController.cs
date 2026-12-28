using Cartly_MVC.Data;
using Cartly_MVC.Extensions;
using Cartly_MVC.Models;
using Cartly_MVC.Services;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Areas.Admin.Controllers;

public class ProductsController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly ProductService _productService;
    private readonly ImageService _imageService;

    public ProductsController(ApplicationDbContext context, ProductService productService, ImageService imageService)
    {
        _context = context;
        _productService = productService;
        _imageService = imageService;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, bool? isActive, int pageNumber = 1)
    {
        IQueryable<Product> products = _context.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand);

        if (!string.IsNullOrWhiteSpace(search))
        {
            products = products.Where(p => p.Name.Contains(search.Trim()) || p.Brand.Name.Contains(search.Trim()));
        }
        if (categoryId.HasValue)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }
        if (isActive.HasValue)
        {
            products = products.Where(p => p.IsActive == isActive);
        }

        return View(new AdminProductListViewModel
        {
            Search = search,
            CategoryId = categoryId,
            IsActive = isActive,
            Categories = await GetCategoriesAsync(categoryId),
            Products = await PagedList<Product>.CreateAsync(products.OrderBy(p => p.Name), pageNumber, PageSize)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ProductFormViewModel();
        await LoadListsAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid)
        {
            await LoadListsAsync(model);
            return View("Form", model);
        }

        await _productService.CreateAsync(model, User.GetEmail());
        ShowSuccess($"« {model.Name} » a été ajouté au catalogue.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Product? product = await _productService.FindWithSuppliersAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        var model = new ProductFormViewModel
        {
            ProductId = product.ProductId,
            Name = product.Name,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            LowStockThreshold = product.LowStockThreshold,
            CategoryId = product.CategoryId,
            BrandId = product.BrandId,
            IsActive = product.IsActive,
            ImageUrl = product.ImageUrl,
            Suppliers = product.ProductSuppliers.Select(ps => new ProductSupplierViewModel
            {
                SupplierId = ps.SupplierId,
                IsSelected = true,
                SupplierReference = ps.SupplierReference
            }).ToList()
        };
        await LoadListsAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ProductFormViewModel model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid)
        {
            await LoadListsAsync(model);
            return View("Form", model);
        }

        if (!await _productService.UpdateAsync(model))
        {
            return NotFound();
        }
        ShowSuccess($"« {model.Name} » a été modifié.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        if (!await _productService.ToggleActiveAsync(id))
        {
            return NotFound();
        }
        ShowSuccess("La visibilité du produit a été modifiée.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        ShowMessage(await _productService.DeleteAsync(id));
        return RedirectToAction(nameof(Index));
    }

    // Contrôles qui nécessitent la base de données ou la lecture du fichier.
    private async Task ValidateFormAsync(ProductFormViewModel model)
    {
        if (!await _context.Categories.AnyAsync(c => c.CategoryId == model.CategoryId))
        {
            ModelState.TryAddModelError(nameof(model.CategoryId), "Choisissez une catégorie.");
        }
        if (!await _context.Brands.AnyAsync(b => b.BrandId == model.BrandId))
        {
            ModelState.TryAddModelError(nameof(model.BrandId), "Choisissez une marque.");
        }

        if (model.ImageFile != null)
        {
            string? imageError = await _imageService.ValidateAsync(model.ImageFile);
            if (imageError != null)
            {
                ModelState.AddModelError(nameof(model.ImageFile), imageError);
            }
        }
    }

    private async Task LoadListsAsync(ProductFormViewModel model)
    {
        model.Categories = await GetCategoriesAsync(model.CategoryId);
        model.Brands = new SelectList(
            await _context.Brands.OrderBy(b => b.Name).ToListAsync(), "BrandId", "Name", model.BrandId);

        // Affiche tous les fournisseurs, en gardant ceux déjà cochés.
        List<Supplier> allSuppliers = await _context.Suppliers.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        List<ProductSupplierViewModel> selection = model.Suppliers;
        model.Suppliers = allSuppliers.Select(supplier =>
        {
            ProductSupplierViewModel? selected = selection.FirstOrDefault(s => s.SupplierId == supplier.SupplierId);
            return new ProductSupplierViewModel
            {
                SupplierId = supplier.SupplierId,
                SupplierName = supplier.Name,
                IsSelected = selected?.IsSelected ?? false,
                SupplierReference = selected?.SupplierReference
            };
        }).ToList();
    }

    private async Task<SelectList> GetCategoriesAsync(int? selectedId)
    {
        return new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "CategoryId", "Name", selectedId);
    }
}
