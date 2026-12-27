using ECommerce_MVC.Data;
using ECommerce_MVC.Extensions;
using ECommerce_MVC.Models;
using ECommerce_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.Areas.Admin.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, string? role, int pageNumber = 1)
    {
        // Jointure Users - UserRoles - Roles : l'application attribue un seul rôle par utilisateur.
        IQueryable<UserRowViewModel> users =
            from user in _context.Users
            join userRole in _context.UserRoles on user.Id equals userRole.UserId
            join identityRole in _context.Roles on userRole.RoleId equals identityRole.Id
            orderby user.CreatedAt descending
            select new UserRowViewModel
            {
                Id = user.Id,
                FullName = user.FirstName + " " + user.LastName,
                Email = user.Email!,
                Role = identityRole.Name!,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                OrderCount = user.Orders.Count
            };

        if (!string.IsNullOrWhiteSpace(search))
        {
            users = users.Where(u => u.FullName.Contains(search.Trim()) || u.Email.Contains(search.Trim()));
        }
        if (!string.IsNullOrEmpty(role))
        {
            users = users.Where(u => u.Role == role);
        }

        return View(new UserListViewModel
        {
            Search = search,
            Role = role,
            Users = await PagedList<UserRowViewModel>.CreateAsync(users, pageNumber, PageSize)
        });
    }

    public async Task<IActionResult> Details(string id)
    {
        ApplicationUser? user = await _context.Users.AsNoTracking()
            .Include(u => u.Addresses)
            .Include(u => u.Orders.OrderByDescending(o => o.OrderDate)).ThenInclude(o => o.Payments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        return View(new UserDetailsViewModel
        {
            User = user,
            Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? string.Empty,
            TotalPaid = user.Orders.SelectMany(o => o.Payments)
                .Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount),
            IsCurrentUser = user.Id == User.GetUserId()
        });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeRole(string id, string role)
    {
        ApplicationUser? user = await FindEditableUserAsync(id);
        if (user == null || !AppRoles.All.Contains(role))
        {
            ShowError("Cette modification n'est pas autorisée.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // Une transaction évite de laisser le compte sans rôle si la seconde étape échoue.
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _userManager.RemoveFromRolesAsync(user, await _userManager.GetRolesAsync(user));
        await _userManager.AddToRoleAsync(user, role);
        await _userManager.UpdateSecurityStampAsync(user);
        await transaction.CommitAsync();

        ShowSuccess("Le rôle a été modifié.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(string id)
    {
        ApplicationUser? user = await FindEditableUserAsync(id);
        if (user == null)
        {
            ShowError("Cette modification n'est pas autorisée.");
            return RedirectToAction(nameof(Details), new { id });
        }

        user.IsActive = !user.IsActive;

        // Changer ce jeton déconnecte l'utilisateur s'il a une session ouverte (UpdateSecurityStampAsync enregistre aussi IsActive).
        await _userManager.UpdateSecurityStampAsync(user);
        ShowSuccess(user.IsActive ? "Le compte a été réactivé." : "Le compte a été désactivé.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // Un administrateur ne peut pas modifier son propre compte ici :
    // il reste ainsi toujours au moins un administrateur actif.
    private async Task<ApplicationUser?> FindEditableUserAsync(string id)
    {
        return id == User.GetUserId() ? null : await _userManager.FindByIdAsync(id);
    }
}
