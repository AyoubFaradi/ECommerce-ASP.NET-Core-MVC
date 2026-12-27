using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using ECommerce_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Services;

public class ProductService
{
    private const int CatalogPageSize = 9;

    private readonly ApplicationDbContext _context;
    private readonly ImageService _imageService;

    public ProductService(ApplicationDbContext context, ImageService imageService)
    {
        _context = context;
        _imageService = imageService;
    }

    // ---------- Boutique ----------

    // Produits visibles par les clients : produit actif dans une catégorie active.
    private IQueryable<Product> VisibleProducts =>
        _context.Products.AsNoTracking().Where(p => p.IsActive && p.Category.IsActive);

    // Sélectionne seulement les colonnes nécessaires à une carte produit.
    private static IQueryable<ProductCardViewModel> ToCards(IQueryable<Product> products)
    {
        return products.Select(p => new ProductCardViewModel
        {
            ProductId = p.ProductId,
            Name = p.Name,
            ShortDescription = p.ShortDescription,
            BrandName = p.Brand.Name,
            ImageUrl = p.ImageUrl,
            Price = p.Price,
            StockQuantity = p.StockQuantity,
            LowStockThreshold = p.LowStockThreshold,
            AverageRating = p.Reviews.Average(r => (double?)r.Rating) ?? 0,
            ReviewCount = p.Reviews.Count
        });
    }

    // Les plus vendus, hors commandes annulées.
    public async Task<List<ProductCardViewModel>> GetPopularAsync(int count)
    {
        IQueryable<Product> products = VisibleProducts
            .Where(p => p.StockQuantity > 0)
            .OrderByDescending(p => p.OrderItems
                .Where(i => i.Order.Status != OrderStatus.Cancelled)
                .Sum(i => i.Quantity))
            .ThenBy(p => p.Name)
            .Take(count);

        return await ToCards(products).ToListAsync();
    }

    public async Task<List<ProductCardViewModel>> GetNewestAsync(int count)
    {
        IQueryable<Product> products = VisibleProducts
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.ProductId)
            .Take(count);

        return await ToCards(products).ToListAsync();
    }

    public async Task<ProductListViewModel> SearchAsync(ProductFilterViewModel filter)
    {
        IQueryable<Product> products = VisibleProducts;

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            string search = filter.Search.Trim();
            products = products.Where(p =>
                p.Name.Contains(search) || p.ShortDescription.Contains(search) || p.Brand.Name.Contains(search));
        }
        if (filter.CategoryId.HasValue)
        {
            products = products.Where(p => p.CategoryId == filter.CategoryId);
        }
        if (filter.BrandId.HasValue)
        {
            products = products.Where(p => p.BrandId == filter.BrandId);
        }
        if (filter.MinPrice.HasValue)
        {
            products = products.Where(p => p.Price >= filter.MinPrice);
        }
        if (filter.MaxPrice.HasValue)
        {
            products = products.Where(p => p.Price <= filter.MaxPrice);
        }
        if (filter.InStockOnly)
        {
            products = products.Where(p => p.StockQuantity > 0);
        }

        products = filter.Sort switch
        {
            "price_asc" => products.OrderBy(p => p.Price).ThenBy(p => p.ProductId),
            "price_desc" => products.OrderByDescending(p => p.Price).ThenBy(p => p.ProductId),
            "name" => products.OrderBy(p => p.Name).ThenBy(p => p.ProductId),
            _ => products.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.ProductId)
        };

        return new ProductListViewModel
        {
            Filter = filter,
            Products = await PagedList<ProductCardViewModel>.CreateAsync(ToCards(products), filter.PageNumber, CatalogPageSize),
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
        Product? product = await VisibleProducts
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.ProductId == productId);
        if (product == null)
        {
            return null;
        }

        List<Review> reviews = await _context.Reviews.AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        IQueryable<Product> similarProducts = VisibleProducts
            .Where(p => p.CategoryId == product.CategoryId && p.ProductId != productId)
            .OrderBy(p => p.Name)
            .Take(4);

        return new ProductDetailsViewModel
        {
            Product = product,
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating),
            IsFavorite = userId != null
                && await _context.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId),
            SimilarProducts = await ToCards(similarProducts).ToListAsync()
        };
    }

    public async Task<List<ProductCardViewModel>> GetFavoritesAsync(string userId)
    {
        IQueryable<Product> products = VisibleProducts
            .Where(p => p.Favorites.Any(f => f.UserId == userId))
            .OrderBy(p => p.Name);

        return await ToCards(products).ToListAsync();
    }

    // ---------- Administration ----------

    public async Task<Product?> FindWithSuppliersAsync(int productId)
    {
        return await _context.Products
            .Include(p => p.ProductSuppliers)
            .FirstOrDefaultAsync(p => p.ProductId == productId);
    }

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

        _context.Products.Add(product);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(ProductFormViewModel form)
    {
        Product? product = await FindWithSuppliersAsync(form.ProductId);
        if (product == null)
        {
            return false;
        }

        // Le stock n'est pas modifié ici : il change seulement par un mouvement de stock.
        await CopyFormAsync(form, product);
        await _context.SaveChangesAsync();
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
        Product? product = await _context.Products.FindAsync(productId);
        if (product == null)
        {
            return false;
        }

        product.IsActive = !product.IsActive;
        await _context.SaveChangesAsync();
        return true;
    }

    // Un produit déjà commandé ne peut pas être supprimé, pour préserver l'historique.
    public async Task<ServiceResult> DeleteAsync(int productId)
    {
        Product? product = await _context.Products.FindAsync(productId);
        if (product == null)
        {
            return ServiceResult.Fail("Produit introuvable.");
        }
        if (await _context.OrderItems.AnyAsync(i => i.ProductId == productId))
        {
            return ServiceResult.Fail($"« {product.Name} » figure dans des commandes : désactivez-le au lieu de le supprimer.");
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        _imageService.DeleteUploaded(product.ImageUrl);
        return ServiceResult.Ok($"« {product.Name} » a été supprimé.");
    }
}
