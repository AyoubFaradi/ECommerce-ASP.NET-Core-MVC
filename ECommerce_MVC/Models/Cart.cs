namespace ECommerce_MVC.Models;

// Chaque client possède un seul panier, conservé en base entre deux connexions.
public class Cart
{
    public int CartId { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    // Code promo appliqué au panier (facultatif).
    public int? PromotionId { get; set; }
    public Promotion? Promotion { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}

public class CartItem
{
    public int CartItemId { get; set; }

    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
}
