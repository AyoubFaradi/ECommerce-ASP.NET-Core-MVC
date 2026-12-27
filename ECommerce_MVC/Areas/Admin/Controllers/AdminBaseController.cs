using ECommerce_MVC.Controllers;
using ECommerce_MVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.Areas.Admin.Controllers;

// Protège toute l'administration : il faut être Admin ou Manager.
// Les pages réservées à l'Admin ajoutent [Authorize(Roles = AppRoles.Admin)].
[Area("Admin")]
[Authorize(Roles = AppRoles.AdminOrManager)]
public abstract class AdminBaseController : BaseController
{
    protected const int PageSize = 10;
}
