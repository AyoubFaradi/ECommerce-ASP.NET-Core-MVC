using ECommerce_MVC.Data;
using ECommerce_MVC.Models;
using ECommerce_MVC.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce_MVC.Services;

public class CartService
{
    private readonly ApplicationDbContext _context;
    private readonly PromotionService _promotionService;
    private readonly StoreSettings _store;

    public CartService(ApplicationDbContext context, PromotionService promotionService, IOptions<StoreSettings> store)
    {
        _context = context;
        _promotionService = promotionService;
        _store = store.Value;
    }

    public async Task<int> CountItemsAsync(string userId)
    {
        return await _context.CartItems
            .Where(i => i.Cart.UserId == userId)
            .SumAsync(i => i.Quantity);
    }

    // Charge le panier et calcule tous les montants (sous-total, remise, livraison, total).
    public async Task<CartViewModel> GetCartAsync(string userId)
    {
        Cart? cart = await _context.Carts
            .AsNoTracking()
            .Include(c => c.Promotion)
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart == null)
        {
            return new CartViewModel();
        }

        var model = new CartViewModel
        {
            CartId = cart.CartId,
            Promotion = cart.Promotion != null && cart.Promotion.IsValidNow ? cart.Promotion : null,
            Lines = cart.Items.OrderBy(i => i.CartItemId).Select(i => new CartLineViewModel
            {
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                ImageUrl = i.Product.ImageUrl,
                UnitPrice = i.Product.Price,
                Quantity = i.Quantity,
                StockQuantity = i.Product.StockQuantity,
                IsProductActive = i.Product.IsActive && i.Product.Category.IsActive
            }).ToList()
        };

        CalculateTotals(model);
        return model;
    }

    // Règle RG-06 : total = somme des lignes + livraison - remise.
    private void CalculateTotals(CartViewModel cart)
    {
        cart.Subtotal = cart.Lines.Sum(line => line.LineTotal);
        cart.Discount = PromotionService.CalculateDiscount(cart.Promotion, cart.Subtotal);

        decimal amountAfterDiscount = cart.Subtotal - cart.Discount;
        bool isShippingFree = cart.IsEmpty || amountAfterDiscount >= _store.FreeShippingThreshold;

        cart.ShippingCost = isShippingFree ? 0 : _store.ShippingCost;
        cart.Total = amountAfterDiscount + cart.ShippingCost;
    }

    public async Task<ServiceResult> AddAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1)
        {
            return ServiceResult.Fail("La quantité doit être supérieure à 0.");
        }

        Product? product = await _context.Products
            .FirstOrDefaultAsync(p => p.ProductId == productId && p.IsActive && p.Category.IsActive);

        if (product == null)
        {
            return ServiceResult.Fail("Ce produit n'est plus disponible.");
        }

        Cart cart = await GetOrCreateCartAsync(userId);
        CartItem? item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        int quantityInCart = item?.Quantity ?? 0;

        // Soustraction plutôt qu'addition : évite un dépassement si la quantité envoyée est énorme.
        if (quantity > product.StockQuantity - quantityInCart)
        {
            return ServiceResult.Fail($"Stock insuffisant : {product.StockQuantity} disponible(s), {quantityInCart} déjà dans votre panier.");
        }

        if (item == null)
        {
            cart.Items.Add(new CartItem { ProductId = productId, Quantity = quantity });
        }
        else
        {
            item.Quantity += quantity;
        }

        cart.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok($"« {product.Name} » a été ajouté au panier.");
    }

    public async Task<ServiceResult> UpdateQuantityAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1)
        {
            return ServiceResult.Fail("La quantité doit être supérieure à 0.");
        }

        CartItem? item = await FindItemAsync(userId, productId);
        if (item == null)
        {
            return ServiceResult.Fail("Ce produit n'est pas dans votre panier.");
        }

        if (quantity > item.Product.StockQuantity)
        {
            return ServiceResult.Fail($"Stock insuffisant : {item.Product.StockQuantity} exemplaire(s) disponible(s).");
        }

        item.Quantity = quantity;
        item.Cart.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("La quantité a été mise à jour.");
    }

    public async Task<ServiceResult> RemoveAsync(string userId, int productId)
    {
        CartItem? item = await FindItemAsync(userId, productId);
        if (item == null)
        {
            return ServiceResult.Fail("Ce produit n'est pas dans votre panier.");
        }

        _context.CartItems.Remove(item);
        item.Cart.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Le produit a été retiré du panier.");
    }

    public async Task<ServiceResult> ApplyPromotionAsync(string userId, string? code)
    {
        Promotion? promotion = await _promotionService.FindValidAsync(code);
        if (promotion == null)
        {
            return ServiceResult.Fail("Ce code promo est inconnu ou n'est plus valide.");
        }

        Cart cart = await GetOrCreateCartAsync(userId);
        cart.PromotionId = promotion.PromotionId;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok($"Le code {promotion.Code} a été appliqué.");
    }

    public async Task RemovePromotionAsync(string userId)
    {
        Cart cart = await GetOrCreateCartAsync(userId);
        cart.PromotionId = null;
        await _context.SaveChangesAsync();
    }

    private async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        Cart? cart = await _context.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart == null)
        {
            cart = new Cart { UserId = userId };
            _context.Carts.Add(cart);
        }
        return cart;
    }

    private async Task<CartItem?> FindItemAsync(string userId, int productId)
    {
        return await _context.CartItems
            .Include(i => i.Cart)
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Cart.UserId == userId && i.ProductId == productId);
    }
}
