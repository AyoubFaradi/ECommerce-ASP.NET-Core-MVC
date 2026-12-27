using ECommerce_MVC.Models;

namespace ECommerce_MVC.ViewModels;

public class CartLineViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int StockQuantity { get; set; }
    public bool IsProductActive { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
    public bool IsAvailable => IsProductActive && Quantity <= StockQuantity;
}

public class CartViewModel
{
    public int CartId { get; set; }
    public List<CartLineViewModel> Lines { get; set; } = [];
    public Promotion? Promotion { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Total { get; set; }

    public bool IsEmpty => Lines.Count == 0;
    public bool CanCheckout => !IsEmpty && Lines.All(line => line.IsAvailable);
}
