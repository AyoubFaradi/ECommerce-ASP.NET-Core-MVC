using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using ECommerce_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Services;

public class DashboardService
{
    private const int MonthsInChart = 6;

    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardViewModel> GetAsync()
    {
        return new DashboardViewModel
        {
            ProductCount = await _context.Products.CountAsync(),
            CustomerCount = await CountCustomersAsync(),
            OrderCount = await _context.Orders.CountAsync(),
            PendingOrderCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending),

            // Règle du chiffre d'affaires : somme des paiements au statut « Payé ».
            // Les commandes annulées sont exclues, car leur paiement devient « Remboursé » ou « Annulé ».
            Revenue = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Paid).SumAsync(p => p.Amount),

            OutOfStockCount = await _context.Products.CountAsync(p => p.IsActive && p.StockQuantity == 0),
            LowStockCount = await _context.Products.CountAsync(p =>
                p.IsActive && p.StockQuantity > 0 && p.StockQuantity <= p.LowStockThreshold),
            ProductsToRestock = await _context.Products.AsNoTracking()
                .Where(p => p.IsActive && p.StockQuantity <= p.LowStockThreshold)
                .OrderBy(p => p.StockQuantity).Take(6).ToListAsync(),
            LatestOrders = await _context.Orders.AsNoTracking()
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate).Take(6).ToListAsync(),
            MonthlySales = await GetMonthlySalesAsync(),
            OrdersByStatus = await _context.Orders
                .GroupBy(o => o.Status)
                .ToDictionaryAsync(group => group.Key, group => group.Count())
        };
    }

    private async Task<int> CountCustomersAsync()
    {
        return await (from userRole in _context.UserRoles
                      join role in _context.Roles on userRole.RoleId equals role.Id
                      where role.Name == AppRoles.Customer
                      select userRole).CountAsync();
    }

    // Chiffre d'affaires des derniers mois ; un mois sans vente apparaît avec la valeur 0.
    private async Task<List<MonthlySalesViewModel>> GetMonthlySalesAsync()
    {
        DateTime currentMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime firstMonth = currentMonth.AddMonths(1 - MonthsInChart);

        var salesByMonth = await _context.Payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= firstMonth)
            .GroupBy(p => new { p.PaidAt!.Value.Year, p.PaidAt!.Value.Month })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                Revenue = group.Sum(p => p.Amount),
                Count = group.Count()
            })
            .ToListAsync();

        var result = new List<MonthlySalesViewModel>();
        for (int i = 0; i < MonthsInChart; i++)
        {
            DateTime month = firstMonth.AddMonths(i);
            var sales = salesByMonth.FirstOrDefault(s => s.Year == month.Year && s.Month == month.Month);
            result.Add(new MonthlySalesViewModel
            {
                Month = month,
                Revenue = sales?.Revenue ?? 0,
                OrderCount = sales?.Count ?? 0
            });
        }
        return result;
    }
}
