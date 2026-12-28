using System.ComponentModel.DataAnnotations;
using Cartly_MVC.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Cartly_MVC.ViewModels;

public class ProductFormViewModel
{
    public int ProductId { get; set; }

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(150, ErrorMessage = "Le nom ne peut pas dépasser {1} caractères.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Description courte")]
    [Required(ErrorMessage = "La description courte est obligatoire.")]
    [StringLength(200, ErrorMessage = "La description courte ne peut pas dépasser {1} caractères.")]
    public string ShortDescription { get; set; } = string.Empty;

    [Display(Name = "Description")]
    [Required(ErrorMessage = "La description est obligatoire.")]
    [StringLength(2000, ErrorMessage = "La description ne peut pas dépasser {1} caractères.")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Prix")]
    [Required(ErrorMessage = "Le prix est obligatoire.")]
    [Range(0.01, 1000000, ErrorMessage = "Le prix doit être supérieur à 0.")]
    public decimal Price { get; set; }

    [Display(Name = "Stock initial")]
    [Required(ErrorMessage = "Le stock est obligatoire.")]
    [Range(0, 100000, ErrorMessage = "Le stock doit être compris entre {1} et {2}.")]
    public int StockQuantity { get; set; }

    [Display(Name = "Seuil de stock faible")]
    [Required(ErrorMessage = "Le seuil est obligatoire.")]
    [Range(0, 10000, ErrorMessage = "Le seuil doit être compris entre {1} et {2}.")]
    public int LowStockThreshold { get; set; } = 5;

    [Display(Name = "Catégorie")]
    [Required(ErrorMessage = "Choisissez une catégorie.")]
    [Range(1, int.MaxValue, ErrorMessage = "Choisissez une catégorie.")]
    public int CategoryId { get; set; }

    [Display(Name = "Marque")]
    [Required(ErrorMessage = "Choisissez une marque.")]
    [Range(1, int.MaxValue, ErrorMessage = "Choisissez une marque.")]
    public int BrandId { get; set; }

    [Display(Name = "Produit visible dans la boutique")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Image")]
    public IFormFile? ImageFile { get; set; }

    public string? ImageUrl { get; set; }

    public List<ProductSupplierViewModel> Suppliers { get; set; } = [];

    // Listes déroulantes, rechargées par le contrôleur.
    public SelectList? Categories { get; set; }
    public SelectList? Brands { get; set; }
}

public class ProductSupplierViewModel
{
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public bool IsSelected { get; set; }

    [StringLength(60, ErrorMessage = "La référence ne peut pas dépasser {1} caractères.")]
    public string? SupplierReference { get; set; }
}

public class AdminProductListViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public bool? IsActive { get; set; }
    public SelectList? Categories { get; set; }
    public PagedList<Product> Products { get; set; } = new();
}

public class CategoryFormViewModel
{
    public int CategoryId { get; set; }

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80, ErrorMessage = "Le nom ne peut pas dépasser {1} caractères.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Description")]
    [StringLength(300, ErrorMessage = "La description ne peut pas dépasser {1} caractères.")]
    public string? Description { get; set; }

    [Display(Name = "Catégorie visible dans la boutique")]
    public bool IsActive { get; set; } = true;
}

public class BrandFormViewModel
{
    public int BrandId { get; set; }

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80, ErrorMessage = "Le nom ne peut pas dépasser {1} caractères.")]
    public string Name { get; set; } = string.Empty;
}

public class SupplierFormViewModel
{
    public int SupplierId { get; set; }

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(120, ErrorMessage = "Le nom ne peut pas dépasser {1} caractères.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "E-mail")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [StringLength(150, ErrorMessage = "L'adresse e-mail est trop longue.")]
    public string? Email { get; set; }

    [Display(Name = "Téléphone")]
    [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
    [StringLength(30, ErrorMessage = "Le numéro de téléphone est trop long.")]
    public string? Phone { get; set; }

    [Display(Name = "Adresse")]
    [StringLength(250, ErrorMessage = "L'adresse ne peut pas dépasser {1} caractères.")]
    public string? Address { get; set; }
}

public class PromotionFormViewModel : IValidatableObject
{
    public int PromotionId { get; set; }

    [Display(Name = "Code")]
    [Required(ErrorMessage = "Le code est obligatoire.")]
    [RegularExpression("^[A-Za-z0-9]{3,30}$", ErrorMessage = "Le code doit contenir de 3 à 30 lettres ou chiffres, sans espace.")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Type de remise")]
    [Required(ErrorMessage = "Choisissez un type de remise.")]
    [EnumDataType(typeof(DiscountType), ErrorMessage = "Choisissez un type de remise.")]
    public DiscountType DiscountType { get; set; }

    [Display(Name = "Valeur")]
    [Required(ErrorMessage = "La valeur est obligatoire.")]
    [Range(0.01, 100000, ErrorMessage = "La valeur doit être supérieure à 0.")]
    public decimal DiscountValue { get; set; }

    [Display(Name = "Date de début")]
    [Required(ErrorMessage = "La date de début est obligatoire.")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Display(Name = "Date de fin")]
    [Required(ErrorMessage = "La date de fin est obligatoire.")]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(1);

    [Display(Name = "Code actif")]
    public bool IsActive { get; set; } = true;

    // Règles qui comparent plusieurs champs entre eux.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
        {
            yield return new ValidationResult("La date de fin doit suivre la date de début.", [nameof(EndDate)]);
        }

        if (DiscountType == DiscountType.Percentage && DiscountValue > 100)
        {
            yield return new ValidationResult("Un pourcentage ne peut pas dépasser 100.", [nameof(DiscountValue)]);
        }
    }
}

public class StockMovementFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Choisissez un produit.")]
    public int ProductId { get; set; }

    [Display(Name = "Type de mouvement")]
    [Required(ErrorMessage = "Choisissez un type de mouvement.")]
    [EnumDataType(typeof(StockMovementType), ErrorMessage = "Choisissez un type de mouvement.")]
    public StockMovementType Type { get; set; }

    [Display(Name = "Quantité")]
    [Required(ErrorMessage = "La quantité est obligatoire.")]
    [Range(1, 100000, ErrorMessage = "La quantité doit être supérieure à 0.")]
    public int Quantity { get; set; } = 1;

    [Display(Name = "Fournisseur (entrée uniquement)")]
    public int? SupplierId { get; set; }

    [Display(Name = "Motif")]
    [Required(ErrorMessage = "Le motif est obligatoire.")]
    [StringLength(200, ErrorMessage = "Le motif ne peut pas dépasser {1} caractères.")]
    public string Reason { get; set; } = string.Empty;

    // Données d'affichage, rechargées par le contrôleur.
    public Product? Product { get; set; }
    public SelectList? Suppliers { get; set; }
    public List<StockMovement> RecentMovements { get; set; } = [];
}

public class StockListViewModel
{
    public string? Search { get; set; }
    public string? Level { get; set; }
    public PagedList<Product> Products { get; set; } = new();
}

public class UserRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int OrderCount { get; set; }
}

public class UserListViewModel
{
    public string? Search { get; set; }
    public string? Role { get; set; }
    public PagedList<UserRowViewModel> Users { get; set; } = new();
}

public class UserDetailsViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public string Role { get; set; } = string.Empty;
    public decimal TotalPaid { get; set; }
    public bool IsCurrentUser { get; set; }
}

public class MonthlySalesViewModel
{
    public DateTime Month { get; set; }
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
}

public class DashboardViewModel
{
    public int ProductCount { get; set; }
    public int CustomerCount { get; set; }
    public int OrderCount { get; set; }
    public int PendingOrderCount { get; set; }
    public decimal Revenue { get; set; }
    public int OutOfStockCount { get; set; }
    public int LowStockCount { get; set; }
    public List<Product> ProductsToRestock { get; set; } = [];
    public List<Order> LatestOrders { get; set; } = [];
    public List<MonthlySalesViewModel> MonthlySales { get; set; } = [];
    public Dictionary<OrderStatus, int> OrdersByStatus { get; set; } = [];
}
