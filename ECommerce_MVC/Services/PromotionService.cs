using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Services;

public class PromotionService
{
    private readonly ApplicationDbContext _context;

    public PromotionService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Retourne le code promo s'il existe et s'il est valide aujourd'hui, sinon null.
    public async Task<Promotion?> FindValidAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        string normalizedCode = code.Trim().ToUpperInvariant();
        Promotion? promotion = await _context.Promotions.FirstOrDefaultAsync(p => p.Code == normalizedCode);

        return promotion != null && promotion.IsValidNow ? promotion : null;
    }

    public async Task<List<Promotion>> GetCurrentAsync()
    {
        DateTime today = DateTime.Today;
        return await _context.Promotions
            .Where(p => p.IsActive && p.StartDate <= today && p.EndDate >= today)
            .OrderBy(p => p.EndDate)
            .ToListAsync();
    }

    public static decimal CalculateDiscount(Promotion? promotion, decimal subtotal)
    {
        if (promotion == null || !promotion.IsValidNow)
        {
            return 0;
        }

        decimal discount = promotion.DiscountType == DiscountType.Percentage
            ? subtotal * promotion.DiscountValue / 100
            : promotion.DiscountValue;

        // La remise ne peut pas dépasser le montant des articles.
        return Math.Min(Math.Round(discount, 2, MidpointRounding.AwayFromZero), subtotal);
    }
}
