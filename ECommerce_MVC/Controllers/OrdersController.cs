using ECommerce_MVC.Data;
using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.Services;
using ECommerce_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Controllers;

[Authorize(Roles = AppRoles.Customer)]
public class OrdersController : BaseController
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly CartService _cartService;
    private readonly OrderService _orderService;
    private readonly PaymentService _paymentService;

    public OrdersController(
        ApplicationDbContext context, CartService cartService, OrderService orderService, PaymentService paymentService)
    {
        _context = context;
        _cartService = cartService;
        _orderService = orderService;
        _paymentService = paymentService;
    }

    public async Task<IActionResult> Checkout()
    {
        var model = new CheckoutViewModel();
        await LoadCheckoutDataAsync(model);
        if (!model.Cart.CanCheckout)
        {
            ShowError(model.Cart.IsEmpty
                ? "Votre panier est vide."
                : "Un article de votre panier n'est plus disponible dans la quantité demandée.");
            return RedirectToAction("Index", "Cart");
        }

        model.AddressId = model.Addresses.FirstOrDefault()?.AddressId ?? 0;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CheckoutViewModel model)
    {
        if (ModelState.IsValid)
        {
            ServiceResult result = await _orderService.CreateFromCartAsync(
                User.GetUserId(), User.GetEmail(), model.AddressId, model.PaymentMethod, model.DisplayedTotal);

            ShowMessage(result);
            if (!result.Success)
            {
                return RedirectToAction("Index", "Cart");
            }

            return model.PaymentMethod == PaymentMethod.OnlineSimulated
                ? RedirectToAction(nameof(Pay), new { id = result.Id })
                : RedirectToAction(nameof(Details), new { id = result.Id });
        }

        await LoadCheckoutDataAsync(model);
        return View(nameof(Checkout), model);
    }

    private async Task LoadCheckoutDataAsync(CheckoutViewModel model)
    {
        string userId = User.GetUserId();
        model.Cart = await _cartService.GetCartAsync(userId);
        model.Addresses = await _context.Addresses.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ToListAsync();
    }

    public async Task<IActionResult> History(int pageNumber = 1)
    {
        string userId = User.GetUserId();
        IQueryable<Order> orders = _context.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .AsSplitQuery()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDate);

        return View(await PagedList<Order>.CreateAsync(orders, pageNumber, PageSize));
    }

    public async Task<IActionResult> Details(int id)
    {
        Order? order = await FindMineAsync(id);
        return order == null ? NotFound() : View(order);
    }

    public async Task<IActionResult> Invoice(int id)
    {
        Order? order = await FindMineAsync(id);
        return order == null || order.Status == OrderStatus.Cancelled ? NotFound() : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        ShowMessage(await _orderService.CancelByCustomerAsync(id, User.GetUserId(), User.GetEmail()));
        return RedirectToAction(nameof(Details), new { id });
    }

    // Page de SIMULATION : aucune donnée bancaire n'y est demandée.
    public async Task<IActionResult> Pay(int id)
    {
        Order? order = await _paymentService.FindPayableOrderAsync(id, User.GetUserId());
        return order == null ? RedirectToAction(nameof(Details), new { id }) : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> Pay(int id, bool isAccepted)
    {
        ServiceResult result = await _paymentService.SimulateAsync(id, User.GetUserId(), User.GetEmail(), isAccepted);
        ShowMessage(result);
        return RedirectToAction(result.Success ? nameof(Details) : nameof(Pay), new { id });
    }

    // Le filtre sur UserId garantit qu'un client ne voit que ses propres commandes.
    private async Task<Order?> FindMineAsync(int orderId)
    {
        string userId = User.GetUserId();
        return await _context.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .Include(o => o.StatusHistory)
            .Include(o => o.Promotion)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);
    }
}
