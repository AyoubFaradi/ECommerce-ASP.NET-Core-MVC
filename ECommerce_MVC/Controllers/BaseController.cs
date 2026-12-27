using ECommerce_MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce_MVC.Controllers;

public abstract class BaseController : Controller
{
    // Prépare le message affiché en haut de la page suivante (voir _Messages.cshtml).
    protected void ShowMessage(ServiceResult result)
    {
        TempData[result.Success ? "Success" : "Error"] = result.Message;
    }

    protected void ShowSuccess(string message) => TempData["Success"] = message;

    protected void ShowError(string message) => TempData["Error"] = message;

    // Url.IsLocalUrl évite une redirection vers un site externe malveillant.
    protected IActionResult RedirectToLocal(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Home", new { area = "" });
    }
}
