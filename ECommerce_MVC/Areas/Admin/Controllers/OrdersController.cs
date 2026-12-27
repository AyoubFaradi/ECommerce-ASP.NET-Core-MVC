using ECommerce_MVC.Data;
using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.Services;
using ECommerce_MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Areas.Admin.Controllers;

public class OrdersController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly OrderService _orderService;

    public OrdersController(ApplicationDbContext context, OrderService orderService)
    {
        _context = context;
        _orderService = orderService;
    }

    public async Task<IActionResult> Index(OrderFilterViewModel filter)
    {
        IQueryable<Order> orders = _context.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Payments);

        if (!string.IsNullOrWhiteSpace(filter.Customer))
        {
            string customer = filter.Customer.Trim();
            orders = orders.Where(o =>
                (o.User.FirstName + " " + o.User.LastName).Contains(customer) || o.User.Email!.Contains(customer));
        }
        if (filter.Status.HasValue)
        {
            orders = orders.Where(o => o.Status == filter.Status);
        }
        if (filter.FromDate.HasValue)
        {
            orders = orders.Where(o => o.OrderDate >= filter.FromDate);
        }
        if (filter.ToDate.HasValue)
        {
            // Inclut toute la journée de fin.
            DateTime dayAfter = filter.ToDate.Value.Date.AddDays(1);
            orders = orders.Where(o => o.OrderDate < dayAfter);
        }

        return View(new AdminOrderListViewModel
        {
            Filter = filter,
            Orders = await PagedList<Order>.CreateAsync(
                orders.OrderByDescending(o => o.OrderDate), filter.PageNumber, PageSize)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        Order? order = await _context.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .Include(o => o.StatusHistory)
            .Include(o => o.Promotion)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.OrderId == id);

        return order == null ? NotFound() : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus currentStatus, OrderStatus newStatus)
    {
        ShowMessage(await _orderService.ChangeStatusAsync(id, currentStatus, newStatus, User.GetEmail()));
        return RedirectToAction(nameof(Details), new { id });
    }
}
