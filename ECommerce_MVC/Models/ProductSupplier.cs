using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

// Table d'association N-N entre Products et Suppliers.
public class ProductSupplier
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    [MaxLength(60)]
    public string? SupplierReference { get; set; }
}
