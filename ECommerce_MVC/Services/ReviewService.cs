using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Services;

public class ReviewService
{
    private readonly ApplicationDbContext _context;

    public ReviewService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Règle RG-09 : seul un client dont la commande a été livrée peut donner son avis.
    public async Task<bool> CanReviewAsync(string userId, int productId)
    {
        return await _context.OrderItems.AnyAsync(i =>
            i.ProductId == productId
            && i.Order.UserId == userId
            && i.Order.Status == OrderStatus.Delivered);
    }

    // Un client a un seul avis par produit : un second envoi remplace le premier.
    public async Task<ServiceResult> SaveAsync(string userId, int productId, int rating, string? comment)
    {
        if (!await CanReviewAsync(userId, productId))
        {
            return ServiceResult.Fail("Vous pourrez donner votre avis une fois ce produit livré.");
        }

        Review? review = await _context.Reviews
            .FirstOrDefaultAsync(r => r.UserId == userId && r.ProductId == productId);
        if (review == null)
        {
            review = new Review { UserId = userId, ProductId = productId };
            _context.Reviews.Add(review);
        }

        review.Rating = rating;
        review.Comment = comment?.Trim();
        review.CreatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Merci, votre avis a été publié.");
    }
}
