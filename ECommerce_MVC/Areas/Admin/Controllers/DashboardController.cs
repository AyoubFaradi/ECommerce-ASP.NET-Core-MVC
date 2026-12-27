using ECommerce_MVC.Models;
using ECommerce_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : AdminBaseController
{
    private readonly DashboardService _dashboardService;

    public DashboardController(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _dashboardService.GetAsync());
    }
}
