using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

// Aucune donnée de carte bancaire n'est demandée ni enregistrée.
public class Payment
{
    public int PaymentId { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? PaidAt { get; set; }

    [MaxLength(60)]
    public string? TransactionReference { get; set; }
}
