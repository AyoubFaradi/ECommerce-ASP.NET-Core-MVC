using Cartly_MVC.Data;
using Cartly_MVC.Extensions;
using Cartly_MVC.Models;
using Cartly_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartly_MVC.Controllers;

[Authorize(Roles = AppRoles.Customer)]
public class AddressesController : BaseController
{
    private readonly ApplicationDbContext _context;

    public AddressesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        string userId = User.GetUserId();
        return View(await _context.Addresses.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.City)
            .ToListAsync());
    }

    [HttpGet]
    public IActionResult Create(string? returnUrl) => View("Form", new AddressViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Create(AddressViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        string userId = User.GetUserId();
        bool isFirstAddress = !await _context.Addresses.AnyAsync(a => a.UserId == userId);

        var address = new Address { UserId = userId };
        _context.Addresses.Add(address);
        await SaveAsync(address, model, isDefault: model.IsDefault || isFirstAddress);
        return RedirectAfterSave(model.ReturnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Address? address = await FindMineAsync(id);
        if (address == null)
        {
            return NotFound();
        }

        return View("Form", new AddressViewModel
        {
            AddressId = address.AddressId,
            Street = address.Street,
            City = address.City,
            PostalCode = address.PostalCode,
            Country = address.Country,
            IsDefault = address.IsDefault
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(AddressViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        Address? address = await FindMineAsync(model.AddressId);
        if (address == null)
        {
            return NotFound();
        }

        await SaveAsync(address, model, model.IsDefault);
        return RedirectAfterSave(model.ReturnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        Address? address = await FindMineAsync(id);
        if (address == null)
        {
            return NotFound();
        }

        _context.Addresses.Remove(address);
        await _context.SaveChangesAsync();
        ShowSuccess("L'adresse a été supprimée.");
        return RedirectToAction(nameof(Index));
    }

    // Un client ne peut accéder qu'à ses propres adresses.
    private async Task<Address?> FindMineAsync(int addressId)
    {
        string userId = User.GetUserId();
        return await _context.Addresses.FirstOrDefaultAsync(a => a.AddressId == addressId && a.UserId == userId);
    }

    private async Task SaveAsync(Address address, AddressViewModel model, bool isDefault)
    {
        // Une seule adresse par défaut : on retire l'indicateur des autres.
        if (isDefault)
        {
            List<Address> otherDefaults = await _context.Addresses
                .Where(a => a.UserId == address.UserId && a.IsDefault && a.AddressId != address.AddressId)
                .ToListAsync();
            otherDefaults.ForEach(a => a.IsDefault = false);
        }

        address.Street = model.Street.Trim();
        address.City = model.City.Trim();
        address.PostalCode = model.PostalCode.Trim();
        address.Country = model.Country.Trim();
        address.IsDefault = isDefault;
        await _context.SaveChangesAsync();
        ShowSuccess("L'adresse a été enregistrée.");
    }

    private IActionResult RedirectAfterSave(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
