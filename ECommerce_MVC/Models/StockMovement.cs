using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

// Journal des entrées et sorties de stock.
public class StockMovement
{
    public int StockMovementId { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    // Fournisseur, uniquement pour un approvisionnement.
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public StockMovementType Type { get; set; }
    public int Quantity { get; set; }

    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [MaxLength(150)]
    public string CreatedBy { get; set; } = string.Empty;
}
