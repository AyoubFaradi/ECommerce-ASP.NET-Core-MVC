using System.Security.Claims;

namespace ECommerce_MVC.Extensions;

public static class ClaimsPrincipalExtensions
{
    // Identifiant de l'utilisateur connecté, à utiliser dans les pages protégées par [Authorize].
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Aucun utilisateur connecté.");

    public static string GetEmail(this ClaimsPrincipal user) =>
        user.Identity?.Name ?? string.Empty;
}
