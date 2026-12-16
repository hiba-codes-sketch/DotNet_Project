using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly AppDbContext _db;
    private readonly ICartService _cart;
    private readonly IOrderService _orders;

    public CheckoutController(AppDbContext db, ICartService cart, IOrderService orders)
    {
        _db = db; _cart = cart; _orders = orders;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vm = await BuildAsync(new CheckoutVm());
        if (!vm.Items.Any())
        {
            TempData["Error"] = "Pehle cart mein kuch products add karein.";
            return RedirectToAction("Index", "Cart");
        }
        vm.SelectedAddressId = vm.Addresses.FirstOrDefault(a => a.IsDefault)?.Id ?? vm.Addresses.FirstOrDefault()?.Id;
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutVm input)
    {
        ShippingInfo? shipping = null;
        Address? newAddress = null;

        if (input.SelectedAddressId.GetValueOrDefault() > 0)
        {
            var a = await _db.Addresses.FirstOrDefaultAsync(x => x.Id == input.SelectedAddressId && x.UserId == UserId);
            if (a == null) ModelState.AddModelError(nameof(input.SelectedAddressId), "Address sahi nahi hai.");
            else shipping = new ShippingInfo(
                a.FullName,
                $"{a.Street}{(string.IsNullOrWhiteSpace(a.Province) ? "" : ", " + a.Province)}{(string.IsNullOrWhiteSpace(a.PostalCode) ? "" : ", " + a.PostalCode)}",
                a.City,
                a.Phone);
        }
        else
        {
            // Naya address
            if (string.IsNullOrWhiteSpace(input.FullName)) ModelState.AddModelError(nameof(input.FullName), "Naam likhein.");
            if (string.IsNullOrWhiteSpace(input.Street)) ModelState.AddModelError(nameof(input.Street), "Address likhein.");
            if (string.IsNullOrWhiteSpace(input.City)) ModelState.AddModelError(nameof(input.City), "City likhein.");
            if (string.IsNullOrWhiteSpace(input.Phone)) ModelState.AddModelError(nameof(input.Phone), "Phone number likhein.");

            if (ModelState.IsValid)
            {
                var hasAny = await _db.Addresses.AnyAsync(x => x.UserId == UserId);
                newAddress = new Address
                {
                    UserId = UserId, FullName = input.FullName!, Street = input.Street!,
                    City = input.City!, Phone = input.Phone!, IsDefault = !hasAny
                };
                shipping = new ShippingInfo(input.FullName!, input.Street!, input.City!, input.Phone!);
            }
        }

        if (!ModelState.IsValid || shipping == null)
            return View(await BuildAsync(input));

        var (order, error) = await _orders.PlaceOrderAsync(UserId, shipping);
        if (order == null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Index", "Cart");
        }
        if (newAddress != null)
        {
            _db.Addresses.Add(newAddress);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Confirmation), new { id = order.Id });
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var order = await _db.Orders.AsNoTracking().Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order == null) return NotFound();
        return View(order);
    }

    private async Task<CheckoutVm> BuildAsync(CheckoutVm vm)
    {
        var cart = await _cart.GetOrCreateCartAsync(UserId);
        var (sub, ship, total) = _orders.CalculateTotals(cart.Items);
        vm.Items = cart.Items.OrderBy(i => i.Id).ToList();
        vm.SubTotal = sub; vm.Shipping = ship; vm.Total = total;
        vm.Addresses = await _db.Addresses.AsNoTracking().Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Id).ToListAsync();
        return vm;
    }
}
