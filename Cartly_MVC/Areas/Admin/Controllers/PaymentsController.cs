using Cartly_MVC.Data;
using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class PaymentsController : AdminBaseController
{
    private readonly ApplicationDbContext _context;

    public PaymentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(PaymentStatus? status, int pageNumber = 1)
    {
        IQueryable<Payment> payments = _context.Payments.AsNoTracking()
            .Include(p => p.Order).ThenInclude(o => o.User);
        if (status.HasValue)
        {
            payments = payments.Where(p => p.Status == status);
        }

        ViewBag.Status = status;
        return View(await PagedList<Payment>.CreateAsync(
            payments.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.PaymentId), pageNumber, PageSize));
    }
}
