using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Services;

// Toutes les modifications de stock passent par cette classe.
public class StockService
{
    private readonly ApplicationDbContext _context;

    public StockService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Diminue le stock uniquement s'il est suffisant.
    // Le test et la mise à jour se font dans UNE seule requête SQL :
    // UPDATE Products SET StockQuantity = StockQuantity - @q WHERE ProductId = @id AND StockQuantity >= @q
    // Deux clients simultanés ne peuvent donc pas acheter le même dernier exemplaire.
    // La méthode doit être appelée dans une transaction, suivie de SaveChangesAsync.
    public async Task<bool> DecreaseAsync(int productId, int quantity, string reason, string createdBy)
    {
        int updatedRows = await _context.Products
            .Where(p => p.ProductId == productId && p.StockQuantity >= quantity)
            .ExecuteUpdateAsync(update => update.SetProperty(p => p.StockQuantity, p => p.StockQuantity - quantity));

        if (updatedRows == 0)
        {
            return false;
        }

        AddMovement(productId, StockMovementType.Out, quantity, reason, createdBy, supplierId: null);
        return true;
    }

    // Même principe que DecreaseAsync, pour une entrée de stock.
    public async Task<bool> IncreaseAsync(int productId, int quantity, string reason, string createdBy, int? supplierId = null)
    {
        int updatedRows = await _context.Products
            .Where(p => p.ProductId == productId)
            .ExecuteUpdateAsync(update => update.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity));

        if (updatedRows == 0)
        {
            return false;
        }

        AddMovement(productId, StockMovementType.In, quantity, reason, createdBy, supplierId);
        return true;
    }

    // Mouvement saisi à la main depuis l'administration.
    public async Task<ServiceResult> RecordManualMovementAsync(
        int productId, StockMovementType type, int quantity, string reason, int? supplierId, string createdBy)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        bool isUpdated = type == StockMovementType.In
            ? await IncreaseAsync(productId, quantity, reason, createdBy, supplierId)
            : await DecreaseAsync(productId, quantity, reason, createdBy);

        if (!isUpdated)
        {
            return ServiceResult.Fail("La sortie demandée dépasse le stock disponible.");
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Ok("Le mouvement de stock a été enregistré.");
    }

    private void AddMovement(int productId, StockMovementType type, int quantity, string reason, string createdBy, int? supplierId)
    {
        _context.StockMovements.Add(new StockMovement
        {
            ProductId = productId,
            Type = type,
            Quantity = quantity,
            Reason = reason,
            CreatedBy = createdBy,
            SupplierId = supplierId
        });
    }
}
