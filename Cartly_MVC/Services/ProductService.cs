using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.Repositories;
using Cartly_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Services;

// Règles métier des produits. Les requêtes sur la table Products sont dans ProductRepository.
public class ProductService
{
    private const int CatalogPageSize = 9;

    private readonly IProductRepository _products;
    private readonly ApplicationDbContext _context;
    private readonly ImageService _imageService;

    public ProductService(IProductRepository products, ApplicationDbContext context, ImageService imageService)
    {
        _products = products;
        _context = context;
        _imageService = imageService;
    }

    // ---------- Boutique ----------

    public Task<List<ProductCardViewModel>> GetPopularAsync(int count) => _products.GetPopularAsync(count);

    public Task<List<ProductCardViewModel>> GetNewestAsync(int count) => _products.GetNewestAsync(count);

    public async Task<ProductListViewModel> SearchAsync(ProductFilterViewModel filter)
    {
        return new ProductListViewModel
        {
            Filter = filter,
            Products = await _products.SearchAsync(filter, CatalogPageSize),
            Categories = await GetActiveCategoriesAsync(),
            Brands = await _context.Brands.AsNoTracking().OrderBy(b => b.Name).ToListAsync()
        };
    }

    public async Task<List<Category>> GetActiveCategoriesAsync()
    {
        return await _context.Categories.AsNoTracking()
            .Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<ProductDetailsViewModel?> GetDetailsAsync(int productId, string? userId)
    {
        Product? product = await _products.FindVisibleAsync(productId);
        if (product == null)
        {
            return null;
        }

        List<Review> reviews = await _context.Reviews.AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return new ProductDetailsViewModel
        {
            Product = product,
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating),
            IsFavorite = userId != null
                && await _context.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId),
            SimilarProducts = await _products.GetSimilarAsync(product, 4)
        };
    }

    public Task<List<ProductCardViewModel>> GetFavoritesAsync(string userId) => _products.GetFavoritesAsync(userId);

    // ---------- Administration ----------

    public Task<Product?> FindWithSuppliersAsync(int productId) => _products.FindWithSuppliersAsync(productId);

    public async Task CreateAsync(ProductFormViewModel form, string createdBy)
    {
        var product = new Product { StockQuantity = form.StockQuantity };
        await CopyFormAsync(form, product);

        if (form.StockQuantity > 0)
        {
            product.StockMovements.Add(new StockMovement
            {
                Type = StockMovementType.In,
                Quantity = form.StockQuantity,
                Reason = "Stock initial",
                CreatedBy = createdBy
            });
        }

        _products.Add(product);
        await _products.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(ProductFormViewModel form)
    {
        Product? product = await _products.FindWithSuppliersAsync(form.ProductId);
        if (product == null)
        {
            return false;
        }

        // Le stock n'est pas modifié ici : il change seulement par un mouvement de stock.
        await CopyFormAsync(form, product);
        await _products.SaveChangesAsync();
        return true;
    }

    private async Task CopyFormAsync(ProductFormViewModel form, Product product)
    {
        product.Name = form.Name.Trim();
        product.ShortDescription = form.ShortDescription.Trim();
        product.Description = form.Description.Trim();
        product.Price = form.Price;
        product.LowStockThreshold = form.LowStockThreshold;
        product.CategoryId = form.CategoryId;
        product.BrandId = form.BrandId;
        product.IsActive = form.IsActive;

        product.ProductSuppliers.Clear();
        foreach (ProductSupplierViewModel supplier in form.Suppliers.Where(s => s.IsSelected))
        {
            product.ProductSuppliers.Add(new ProductSupplier
            {
                SupplierId = supplier.SupplierId,
                SupplierReference = supplier.SupplierReference?.Trim()
            });
        }

        if (form.ImageFile != null)
        {
            string newImageUrl = await _imageService.SaveAsync(form.ImageFile);
            _imageService.DeleteUploaded(product.ImageUrl);
            product.ImageUrl = newImageUrl;
        }
    }

    public async Task<bool> ToggleActiveAsync(int productId)
    {
        Product? product = await _products.FindAsync(productId);
        if (product == null)
        {
            return false;
        }

        product.IsActive = !product.IsActive;
        await _products.SaveChangesAsync();
        return true;
    }

    // Un produit déjà commandé ne peut pas être supprimé, pour préserver l'historique.
    public async Task<ServiceResult> DeleteAsync(int productId)
    {
        Product? product = await _products.FindAsync(productId);
        if (product == null)
        {
            return ServiceResult.Fail("Produit introuvable.");
        }
        if (await _products.HasOrdersAsync(productId))
        {
            return ServiceResult.Fail($"« {product.Name} » figure dans des commandes : désactivez-le au lieu de le supprimer.");
        }

        _products.Remove(product);
        await _products.SaveChangesAsync();
        _imageService.DeleteUploaded(product.ImageUrl);
        return ServiceResult.Ok($"« {product.Name} » a été supprimé.");
    }
}
