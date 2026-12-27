using ECommerce_MVC.Models;

namespace ECommerce_MVC.ViewModels;

public class ProductCardViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class HomeViewModel
{
    public List<Category> Categories { get; set; } = [];
    public List<ProductCardViewModel> PopularProducts { get; set; } = [];
    public List<ProductCardViewModel> NewProducts { get; set; } = [];
    public List<Promotion> Promotions { get; set; } = [];
}

// Critères du catalogue, reçus dans l'URL.
public class ProductFilterViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? BrandId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool InStockOnly { get; set; }
    public string? Sort { get; set; }
    public int PageNumber { get; set; } = 1;
}

public class ProductListViewModel
{
    public ProductFilterViewModel Filter { get; set; } = new();
    public PagedList<ProductCardViewModel> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = [];
    public List<Brand> Brands { get; set; } = [];
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public List<Review> Reviews { get; set; } = [];
    public double AverageRating { get; set; }
    public bool IsFavorite { get; set; }
    public bool CanReview { get; set; }
    public ReviewFormViewModel ReviewForm { get; set; } = new();
    public List<ProductCardViewModel> SimilarProducts { get; set; } = [];
}
