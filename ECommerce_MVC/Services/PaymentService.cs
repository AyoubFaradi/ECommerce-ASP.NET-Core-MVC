using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Services;

// SIMULATION de paiement en ligne : aucune banque n'est contactée, aucune carte n'est demandée.
public class PaymentService
{
    private readonly ApplicationDbContext _context;

    public PaymentService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Retourne la commande du client si elle attend un paiement en ligne, sinon null.
    public async Task<Order?> FindPayableOrderAsync(int orderId, string userId)
    {
        Order? order = await _context.Orders.AsNoTracking()
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);

        return order != null && order.IsWaitingForOnlinePayment ? order : null;
    }

    public async Task<ServiceResult> SimulateAsync(int orderId, string userId, string userEmail, bool isAccepted)
    {
        Order? order = await FindPayableOrderAsync(orderId, userId);
        if (order == null)
        {
            return ServiceResult.Fail("Cette commande n'attend pas de paiement en ligne.");
        }

        Payment payment = order.Payments.First(p => p.Status == PaymentStatus.Pending);
        await using var transaction = await _context.Database.BeginTransactionAsync();

        ServiceResult result = isAccepted
            ? await AcceptAsync(order, payment, userEmail)
            : await RefuseAsync(payment);

        if (result.Success || !isAccepted)
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        return result;
    }

    private async Task<ServiceResult> AcceptAsync(Order order, Payment payment, string userEmail)
    {
        // Même protection que dans OrderService : chaque mise à jour vérifie le statut actuel.
        string reference = "SIMU-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        int updatedPayments = await _context.Payments
            .Where(p => p.PaymentId == payment.PaymentId && p.Status == PaymentStatus.Pending)
            .ExecuteUpdateAsync(update => update
                .SetProperty(p => p.Status, PaymentStatus.Paid)
                .SetProperty(p => p.PaidAt, DateTime.Now)
                .SetProperty(p => p.TransactionReference, reference));

        int updatedOrders = await _context.Orders
            .Where(o => o.OrderId == order.OrderId && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(update => update.SetProperty(o => o.Status, OrderStatus.Confirmed));

        if (updatedPayments == 0 || updatedOrders == 0)
        {
            return ServiceResult.Fail("Cette commande ne peut plus être payée.");
        }

        _context.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.OrderId,
            Status = OrderStatus.Confirmed,
            ChangedBy = userEmail
        });
        return ServiceResult.Ok("Paiement simulé accepté. Votre commande est confirmée.");
    }

    // Le refus est conservé dans l'historique et un nouveau paiement en attente permet de réessayer.
    private async Task<ServiceResult> RefuseAsync(Payment payment)
    {
        int updatedPayments = await _context.Payments
            .Where(p => p.PaymentId == payment.PaymentId && p.Status == PaymentStatus.Pending)
            .ExecuteUpdateAsync(update => update.SetProperty(p => p.Status, PaymentStatus.Failed));

        if (updatedPayments == 1)
        {
            _context.Payments.Add(new Payment
            {
                OrderId = payment.OrderId,
                Method = payment.Method,
                Amount = payment.Amount
            });
        }
        return ServiceResult.Fail("Paiement simulé refusé. Vous pouvez réessayer.");
    }
}
