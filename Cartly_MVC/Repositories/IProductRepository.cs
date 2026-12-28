using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;

namespace Cartly_MVC.Repositories;

// Contrat d'accès aux produits : les services demandent des données sans connaître les requêtes.
public interface IProductRepository
{
    // Boutique : seulement les produits visibles par les clients.
    Task<List<ProductCardViewModel>> GetPopularAsync(int count);
    Task<List<ProductCardViewModel>> GetNewestAsync(int count);
    Task<List<ProductCardViewModel>> GetSimilarAsync(Product product, int count);
    Task<List<ProductCardViewModel>> GetFavoritesAsync(string userId);
    Task<PagedList<ProductCardViewModel>> SearchAsync(ProductFilterViewModel filter, int pageSize);
    Task<Product?> FindVisibleAsync(int productId);

    // Assistant : catalogue transmis à l'IA, puis produits qu'elle recommande.
    Task<List<Product>> GetCatalogAsync(int maxCount);
    Task<List<ProductCardViewModel>> GetByIdsAsync(List<int> productIds);

    // Administration : tous les produits.
    Task<Product?> FindAsync(int productId);
    Task<Product?> FindWithSuppliersAsync(int productId);
    Task<bool> HasOrdersAsync(int productId);
    void Add(Product product);
    void Remove(Product product);
    Task SaveChangesAsync();
}
