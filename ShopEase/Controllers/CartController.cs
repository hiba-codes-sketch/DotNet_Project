using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Services;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    public CartController(ICartService cart, IOrderService orders) { _cart = cart; _orders = orders; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var cart = await _cart.GetOrCreateCartAsync(UserId);
        var (sub, ship, total) = _orders.CalculateTotals(cart.Items);
        return View(new CheckoutVm { Items = cart.Items.OrderBy(i => i.Id).ToList(), SubTotal = sub, Shipping = ship, Total = total });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var (ok, msg) = await _cart.AddAsync(UserId, productId, quantity);
        TempData[ok ? "Success" : "Error"] = msg;
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int quantity)
    {
        var (ok, msg) = await _cart.UpdateAsync(UserId, id, quantity);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        await _cart.RemoveAsync(UserId, id);
        TempData["Success"] = "Item cart se hata diya.";
        return RedirectToAction(nameof(Index));
    }
}
