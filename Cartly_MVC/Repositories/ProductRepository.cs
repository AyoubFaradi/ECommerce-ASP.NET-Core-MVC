using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Repositories;

// Implémentation avec Entity Framework Core.
public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // ---------- Lecture pour la boutique ----------

    // Produits visibles par les clients : produit actif dans une catégorie active.
    private IQueryable<Product> VisibleProducts =>
        _context.Products.AsNoTracking().Where(p => p.IsActive && p.Category.IsActive);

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

    public async Task<PagedList<ProductCardViewModel>> SearchAsync(ProductFilterViewModel filter, int pageSize)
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

        return await PagedList<ProductCardViewModel>.CreateAsync(ToCards(products), filter.PageNumber, pageSize);
    }

    public async Task<Product?> FindVisibleAsync(int productId)
    {
        return await VisibleProducts
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.ProductId == productId);
    }

    public async Task<List<ProductCardViewModel>> GetSimilarAsync(Product product, int count)
    {
        IQueryable<Product> products = VisibleProducts
            .Where(p => p.CategoryId == product.CategoryId && p.ProductId != product.ProductId)
            .OrderBy(p => p.Name)
            .Take(count);

        return await ToCards(products).ToListAsync();
    }

    public async Task<List<ProductCardViewModel>> GetFavoritesAsync(string userId)
    {
        IQueryable<Product> products = VisibleProducts
            .Where(p => p.Favorites.Any(f => f.UserId == userId))
            .OrderBy(p => p.Name);

        return await ToCards(products).ToListAsync();
    }

    // ---------- Assistant ----------

    public async Task<List<Product>> GetCatalogAsync(int maxCount)
    {
        return await VisibleProducts
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .OrderBy(p => p.Name)
            .Take(maxCount)
            .ToListAsync();
    }

    public async Task<List<ProductCardViewModel>> GetByIdsAsync(List<int> productIds)
    {
        return await ToCards(VisibleProducts.Where(p => productIds.Contains(p.ProductId))).ToListAsync();
    }

    // ---------- Administration ----------

    public async Task<Product?> FindAsync(int productId) => await _context.Products.FindAsync(productId);

    public async Task<Product?> FindWithSuppliersAsync(int productId)
    {
        return await _context.Products
            .Include(p => p.ProductSuppliers)
            .FirstOrDefaultAsync(p => p.ProductId == productId);
    }

    public async Task<bool> HasOrdersAsync(int productId)
    {
        return await _context.OrderItems.AnyAsync(i => i.ProductId == productId);
    }

    public void Add(Product product) => _context.Products.Add(product);

    public void Remove(Product product) => _context.Products.Remove(product);

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();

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
}
