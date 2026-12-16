using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Controllers;

[Authorize]
public class AddressesController : Controller
{
    private readonly AppDbContext _db;
    public AddressesController(AppDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() =>
        View(await _db.Addresses.AsNoTracking().Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Id).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View(new Address());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FullName,Street,City,Province,PostalCode,Phone,IsDefault")] Address model)
    {
        ModelState.Remove(nameof(Address.User));
        ModelState.Remove(nameof(Address.UserId));
        if (!ModelState.IsValid) return View(model);

        model.UserId = UserId;
        if (!await _db.Addresses.AnyAsync(a => a.UserId == UserId)) model.IsDefault = true;
        if (model.IsDefault) await ClearDefaultAsync();

        _db.Addresses.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Address save ho gaya.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await _db.Addresses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        return a == null ? NotFound() : View(a);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("FullName,Street,City,Province,PostalCode,Phone,IsDefault")] Address model)
    {
        ModelState.Remove(nameof(Address.User));
        ModelState.Remove(nameof(Address.UserId));
        var a = await _db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (a == null) return NotFound();
        if (!ModelState.IsValid) { model.Id = id; return View(model); }

        if (model.IsDefault)
        {
            await ClearDefaultAsync();
            a.IsDefault = true;
        }
        else
        {
            if (a.IsDefault)
            {
                a.IsDefault = false;
                var next = await _db.Addresses
                    .Where(x => x.UserId == UserId && x.Id != id)
                    .OrderBy(x => x.Id)
                    .FirstOrDefaultAsync();
                if (next != null) next.IsDefault = true;
            }
            else
            {
                a.IsDefault = false;
            }
        }
        a.FullName = model.FullName; a.Street = model.Street; a.City = model.City;
        a.Province = model.Province; a.PostalCode = model.PostalCode; a.Phone = model.Phone;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Address update ho gaya.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await _db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (a != null)
        {
            _db.Addresses.Remove(a);
            await _db.SaveChangesAsync();
            if (a.IsDefault)
            {
                var next = await _db.Addresses.Where(x => x.UserId == UserId).OrderBy(x => x.Id).FirstOrDefaultAsync();
                if (next != null) { next.IsDefault = true; await _db.SaveChangesAsync(); }
            }
            TempData["Success"] = "Address delete ho gaya.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task ClearDefaultAsync()
    {
        var current = await _db.Addresses.Where(a => a.UserId == UserId && a.IsDefault).ToListAsync();
        foreach (var c in current) c.IsDefault = false;
    }
}
