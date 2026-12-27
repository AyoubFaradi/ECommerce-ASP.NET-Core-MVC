using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

public class Order
{
    public int OrderId { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int? AddressId { get; set; }
    public Address? Address { get; set; }

    // Copie de l'adresse au moment de la commande :
    // l'historique reste juste même si le client modifie ou supprime son adresse.
    [MaxLength(500)]
    public string ShippingAddress { get; set; } = string.Empty;

    public DateTime OrderDate { get; set; } = DateTime.Now;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Total { get; set; }

    public int? PromotionId { get; set; }
    public Promotion? Promotion { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();

    // Numéro affiché au client, ex. : CMD-00012.
    public string Number => $"CMD-{OrderId:D5}";

    // Nécessite que Payments soit chargé (Include).
    public bool IsWaitingForOnlinePayment =>
        Status != OrderStatus.Cancelled
        && Payments.Any(p => p.Method == PaymentMethod.OnlineSimulated && p.Status == PaymentStatus.Pending);
}

public class OrderItem
{
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    // Nom et prix copiés au moment de la commande (règle RG-07).
    [MaxLength(150)]
    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

// Trace de chaque changement de statut (cahier des charges, section 5.4).
public class OrderStatusHistory
{
    public int OrderStatusHistoryId { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus Status { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.Now;

    [MaxLength(150)]
    public string ChangedBy { get; set; } = string.Empty;
}
