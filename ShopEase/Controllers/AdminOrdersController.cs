using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Configurations;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.Services;

namespace ShopEase.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminOrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly IOrderService _orders;
    public AdminOrdersController(AppDbContext db, IOrderService orders) { _db = db; _orders = orders; }

    public async Task<IActionResult> Index(OrderStatus? status, string? q)
    {
        IQueryable<Order> query = _db.Orders.AsNoTracking().Include(o => o.User).Include(o => o.Items);
        if (status.HasValue) query = query.Where(o => o.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(o => o.OrderNumber.Contains(q) || o.ShipFullName.Contains(q));

        ViewBag.Status = status;
        ViewBag.Q = q;
        return View(await query.OrderByDescending(o => o.OrderDate).Take(200).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.User).Include(o => o.Payment)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);
        return order == null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var (ok, msg) = await _orders.UpdateStatusAsync(id, status);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Details), new { id });
    }
}
