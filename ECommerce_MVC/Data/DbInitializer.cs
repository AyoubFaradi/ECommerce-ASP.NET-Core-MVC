using ECommerce_MVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Data;

// Exécuté au démarrage : applique les migrations, crée les rôles et les comptes de démonstration.
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, bool addDemoData)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        await CreateRolesAsync(services.GetRequiredService<RoleManager<IdentityRole>>());
        await CreateAccountAsync(services, "Admin", AppRoles.Admin, "Alice", "Martin");

        if (addDemoData)
        {
            await CreateAccountAsync(services, "Manager", AppRoles.Manager, "Marc", "Leroy");
            await CreateAccountAsync(services, "Customer", AppRoles.Customer, "Claire", "Dubois");
            string? customerEmail = services.GetRequiredService<IConfiguration>()["DemoAccounts:CustomerEmail"];
            await DemoDataSeeder.SeedAsync(context, customerEmail);
        }
    }

    private static async Task CreateRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (string role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    // Les mots de passe viennent des « User Secrets », jamais du code ni de appsettings.json.
    // Sans mot de passe configuré, le compte n'est pas créé.
    private static async Task CreateAccountAsync(
        IServiceProvider services, string accountName, string role, string firstName, string lastName)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        string? email = configuration[$"DemoAccounts:{accountName}Email"];
        string? password = configuration[$"DemoAccounts:{accountName}Password"];
        if (string.IsNullOrEmpty(email) || await userManager.FindByEmailAsync(email) != null)
        {
            return;
        }
        if (string.IsNullOrEmpty(password))
        {
            logger.LogWarning(
                "Compte {Role} non créé : définissez DemoAccounts:{Account}Password dans les User Secrets.", role, accountName);
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName
        };

        IdentityResult result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
        }
        else
        {
            logger.LogError("Compte {Role} non créé : {Errors}", role,
                string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
