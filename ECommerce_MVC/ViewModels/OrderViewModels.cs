using System.ComponentModel.DataAnnotations;
using ECommerce_MVC.Models;

namespace ECommerce_MVC.ViewModels;

public class CheckoutViewModel
{
    [Display(Name = "Adresse de livraison")]
    [Range(1, int.MaxValue, ErrorMessage = "Choisissez une adresse de livraison.")]
    public int AddressId { get; set; }

    [Display(Name = "Mode de paiement")]
    [EnumDataType(typeof(PaymentMethod), ErrorMessage = "Choisissez un mode de paiement.")]
    public PaymentMethod PaymentMethod { get; set; }

    // Total affiché au client : si un prix change entre-temps, la commande est refusée.
    public decimal DisplayedTotal { get; set; }

    // Données d'affichage, rechargées par le contrôleur.
    public CartViewModel Cart { get; set; } = new();
    public List<Address> Addresses { get; set; } = [];
}

public class OrderFilterViewModel
{
    public string? Customer { get; set; }
    public OrderStatus? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
}

public class AdminOrderListViewModel
{
    public OrderFilterViewModel Filter { get; set; } = new();
    public PagedList<Order> Orders { get; set; } = new();
}
