namespace ECommerce_MVC.Models;

// Noms des rôles, regroupés ici pour éviter les fautes de frappe dans [Authorize].
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Customer = "Customer";

    public const string AdminOrManager = Admin + "," + Manager;

    public static readonly string[] All = [Admin, Manager, Customer];

    // Nom affiché dans l'administration.
    public static string GetLabel(string role) => role switch
    {
        Admin => "Administrateur",
        Manager => "Gestionnaire",
        Customer => "Client",
        _ => role
    };
}
