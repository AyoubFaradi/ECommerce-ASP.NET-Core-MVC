using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

public enum OrderStatus
{
    [Display(Name = "En attente")] Pending,
    [Display(Name = "Confirmée")] Confirmed,
    [Display(Name = "En préparation")] Preparing,
    [Display(Name = "Expédiée")] Shipped,
    [Display(Name = "Livrée")] Delivered,
    [Display(Name = "Annulée")] Cancelled
}

public enum PaymentMethod
{
    [Display(Name = "Paiement à la livraison")] CashOnDelivery,
    [Display(Name = "Paiement en ligne (simulation)")] OnlineSimulated
}

public enum PaymentStatus
{
    [Display(Name = "En attente")] Pending,
    [Display(Name = "Payé")] Paid,
    [Display(Name = "Échoué")] Failed,
    [Display(Name = "Annulé")] Cancelled,
    [Display(Name = "Remboursé")] Refunded
}

public enum DiscountType
{
    [Display(Name = "Pourcentage")] Percentage,
    [Display(Name = "Montant fixe")] FixedAmount
}

public enum StockMovementType
{
    [Display(Name = "Entrée")] In,
    [Display(Name = "Sortie")] Out
}
