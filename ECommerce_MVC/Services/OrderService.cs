using ECommerce_MVC.Data;
using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Services;

public class OrderService
{
    private readonly ApplicationDbContext _context;
    private readonly CartService _cartService;
    private readonly StockService _stockService;

    public OrderService(ApplicationDbContext context, CartService cartService, StockService stockService)
    {
        _context = context;
        _cartService = cartService;
        _stockService = stockService;
    }

    // Statuts accessibles depuis chaque statut. « Livrée » et « Annulée » sont définitifs.
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Preparing, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    public static OrderStatus[] GetNextStatuses(OrderStatus status) => AllowedTransitions[status];

    // Le client peut annuler tant que la préparation n'a pas commencé.
    public static bool CanCustomerCancel(OrderStatus status) =>
        status is OrderStatus.Pending or OrderStatus.Confirmed;

    // Crée la commande et diminue le stock dans une seule transaction (règle RG-10) :
    // si une étape échoue, rien n'est enregistré.
    public async Task<ServiceResult> CreateFromCartAsync(
        string userId, string userEmail, int addressId, PaymentMethod paymentMethod, decimal displayedTotal)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        CartViewModel cart = await _cartService.GetCartAsync(userId);
        if (cart.IsEmpty)
        {
            return ServiceResult.Fail("Votre panier est vide.");
        }
        if (!cart.CanCheckout)
        {
            return ServiceResult.Fail("Un article de votre panier n'est plus disponible dans la quantité demandée.");
        }
        if (cart.Total != displayedTotal)
        {
            return ServiceResult.Fail("Le montant de votre panier a changé. Vérifiez le récapitulatif avant de confirmer.");
        }

        // Le filtre sur UserId empêche d'utiliser l'adresse d'un autre client.
        Address? address = await _context.Addresses
            .FirstOrDefaultAsync(a => a.AddressId == addressId && a.UserId == userId);
        if (address == null)
        {
            return ServiceResult.Fail("Choisissez une adresse de livraison.");
        }

        // Vider le panier en premier : si le client clique deux fois sur « Confirmer »,
        // la seconde demande trouve un panier vide et s'arrête ici.
        int deletedItems = await _context.CartItems.Where(i => i.CartId == cart.CartId).ExecuteDeleteAsync();
        if (deletedItems != cart.Lines.Count)
        {
            return ServiceResult.Fail("Votre panier a été modifié. Vérifiez-le avant de confirmer.");
        }
        await _context.Carts.Where(c => c.CartId == cart.CartId)
            .ExecuteUpdateAsync(update => update.SetProperty(c => c.PromotionId, (int?)null));

        Order order = BuildOrder(userId, userEmail, cart, address, paymentMethod);
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // Toujours dans le même ordre de produits, pour éviter les interblocages entre deux commandes.
        foreach (OrderItem item in order.Items.OrderBy(i => i.ProductId))
        {
            bool isStockSufficient = await _stockService.DecreaseAsync(
                item.ProductId, item.Quantity, $"Commande {order.Number}", userEmail);

            if (!isStockSufficient)
            {
                return ServiceResult.Fail($"Le stock de « {item.ProductName} » n'est plus suffisant.");
            }
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Ok($"Votre commande {order.Number} a été enregistrée.", order.OrderId);
    }

    private static Order BuildOrder(
        string userId, string userEmail, CartViewModel cart, Address address, PaymentMethod paymentMethod)
    {
        return new Order
        {
            UserId = userId,
            AddressId = address.AddressId,
            ShippingAddress = address.FullAddress,
            Subtotal = cart.Subtotal,
            Discount = cart.Discount,
            ShippingCost = cart.ShippingCost,
            Total = cart.Total,
            PromotionId = cart.Promotion?.PromotionId,
            Items = cart.Lines.Select(line => new OrderItem
            {
                ProductId = line.ProductId,
                ProductName = line.ProductName,
                UnitPrice = line.UnitPrice,
                Quantity = line.Quantity,
                LineTotal = line.LineTotal
            }).ToList(),
            Payments = [new Payment { Method = paymentMethod, Amount = cart.Total }],
            StatusHistory = [new OrderStatusHistory { Status = OrderStatus.Pending, ChangedBy = userEmail }]
        };
    }

    public async Task<ServiceResult> CancelByCustomerAsync(int orderId, string userId, string userEmail)
    {
        Order? order = await _context.Orders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);

        if (order == null)
        {
            return ServiceResult.Fail("Commande introuvable.");
        }
        if (!CanCustomerCancel(order.Status))
        {
            return ServiceResult.Fail("Cette commande ne peut plus être annulée.");
        }

        return await ChangeStatusAsync(orderId, order.Status, OrderStatus.Cancelled, userEmail);
    }

    // expectedStatus : statut affiché à l'utilisateur au moment de son action.
    public async Task<ServiceResult> ChangeStatusAsync(
        int orderId, OrderStatus expectedStatus, OrderStatus newStatus, string changedBy)
    {
        if (!AllowedTransitions.TryGetValue(expectedStatus, out OrderStatus[]? nextStatuses) || !nextStatuses.Contains(newStatus))
        {
            return ServiceResult.Fail("Ce changement de statut n'est pas autorisé.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // La mise à jour n'a lieu que si le statut n'a pas changé entre-temps :
        // une commande ne peut donc pas être annulée (et son stock restitué) deux fois.
        int updatedRows = await _context.Orders
            .Where(o => o.OrderId == orderId && o.Status == expectedStatus)
            .ExecuteUpdateAsync(update => update.SetProperty(o => o.Status, newStatus));
        if (updatedRows == 0)
        {
            return ServiceResult.Fail("La commande a été modifiée entre-temps. Rechargez la page.");
        }

        Order order = await _context.Orders
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .AsSplitQuery()
            .FirstAsync(o => o.OrderId == orderId);

        if (newStatus == OrderStatus.Confirmed && order.IsWaitingForOnlinePayment)
        {
            return ServiceResult.Fail("Cette commande attend son paiement en ligne : elle ne peut pas encore être confirmée.");
        }

        if (newStatus == OrderStatus.Cancelled)
        {
            await RestoreStockAsync(order, changedBy);
            CancelPayments(order);
        }
        else if (newStatus == OrderStatus.Delivered)
        {
            MarkCashPaymentAsPaid(order);
        }

        _context.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = orderId,
            Status = newStatus,
            ChangedBy = changedBy
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Ok($"La commande {order.Number} est maintenant : {newStatus.GetDisplayName()}.");
    }

    // Règle RG-11 : une annulation remet les articles en stock.
    private async Task RestoreStockAsync(Order order, string changedBy)
    {
        foreach (OrderItem item in order.Items.OrderBy(i => i.ProductId))
        {
            await _stockService.IncreaseAsync(
                item.ProductId, item.Quantity, $"Annulation {order.Number}", changedBy);
        }
    }

    private static void CancelPayments(Order order)
    {
        foreach (Payment payment in order.Payments)
        {
            if (payment.Status == PaymentStatus.Paid)
            {
                payment.Status = PaymentStatus.Refunded;
            }
            else if (payment.Status == PaymentStatus.Pending)
            {
                payment.Status = PaymentStatus.Cancelled;
            }
        }
    }

    // Paiement à la livraison : l'argent est reçu quand la commande est livrée.
    private static void MarkCashPaymentAsPaid(Order order)
    {
        foreach (Payment payment in order.Payments)
        {
            if (payment.Method == PaymentMethod.CashOnDelivery && payment.Status == PaymentStatus.Pending)
            {
                payment.Status = PaymentStatus.Paid;
                payment.PaidAt = DateTime.Now;
            }
        }
    }
}
