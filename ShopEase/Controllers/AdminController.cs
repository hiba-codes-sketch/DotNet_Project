using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Configurations;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AdminController(AppDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db; _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var statusCounts = await _db.Orders.GroupBy(o => o.Status)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync();

        var vm = new DashboardVm
        {
            TotalRevenue = await _db.Orders.Where(o => o.Status != OrderStatus.Cancelled)
                .SumAsync(o => (decimal?)o.Total) ?? 0,
            TotalOrders = await _db.Orders.CountAsync(),
            PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
            TotalCustomers = (await _users.GetUsersInRoleAsync(AppRoles.Customer)).Count,
            TotalProducts = await _db.Products.CountAsync(),
            StatusCounts = statusCounts.ToDictionary(x => x.Key, x => x.Count),
            RecentOrders = await _db.Orders.AsNoTracking().Include(o => o.User)
                .OrderByDescending(o => o.OrderDate).Take(6).ToListAsync(),
            LowStock = await _db.Products.AsNoTracking().Include(p => p.Category)
                .Where(p => p.StockQuantity <= 10).OrderBy(p => p.StockQuantity).Take(8).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Customers()
    {
        var customers = await _users.GetUsersInRoleAsync(AppRoles.Customer);
        var ids = customers.Select(c => c.Id).ToList();

        var totals = (await _db.Orders.Where(o => o.Status != OrderStatus.Cancelled && ids.Contains(o.UserId))
            .GroupBy(o => o.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count(), Sum = g.Sum(o => o.Total) })
            .ToListAsync()).ToDictionary(x => x.UserId);

        var rows = customers.OrderByDescending(c => c.CreatedAt).Select(c => new CustomerRowVm
        {
            Id = c.Id, FullName = c.FullName, Email = c.Email ?? "", Phone = c.PhoneNumber,
            Joined = c.CreatedAt,
            Orders = totals.TryGetValue(c.Id, out var t) ? t.Count : 0,
            Spent = totals.TryGetValue(c.Id, out var t2) ? t2.Sum : 0,
            IsLocked = c.LockoutEnd.HasValue && c.LockoutEnd > DateTimeOffset.UtcNow
        }).ToList();
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCustomer(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null || await _users.IsInRoleAsync(user, AppRoles.Admin)) return NotFound();

        var locked = await _users.IsLockedOutAsync(user);
        await _users.SetLockoutEnabledAsync(user, true);
        await _users.SetLockoutEndDateAsync(user, locked ? null : DateTimeOffset.UtcNow.AddYears(100));
        TempData["Success"] = locked ? $"{user.FullName} ka account unlock ho gaya." : $"{user.FullName} ka account block ho gaya.";
        return RedirectToAction(nameof(Customers));
    }

    public async Task<IActionResult> Reports()
    {
        var since = DateTime.UtcNow.Date.AddDays(-29);

        var recent = await _db.Orders.AsNoTracking()
            .Where(o => o.Status != OrderStatus.Cancelled && o.OrderDate >= since)
            .Select(o => new { o.OrderDate, o.Total }).ToListAsync();

        var days = Enumerable.Range(0, 30).Select(i => since.AddDays(i)).Select(d => new SalesDayVm
        {
            Date = d,
            Orders = recent.Count(o => o.OrderDate.Date == d),
            Revenue = recent.Where(o => o.OrderDate.Date == d).Sum(o => o.Total)
        }).ToList();

        var lines = await _db.OrderItems.AsNoTracking()
            .Where(i => i.Order.Status != OrderStatus.Cancelled && i.Order.OrderDate >= since)
            .Select(i => new { Category = i.Product.Category.Name, i.ProductName, i.UnitPrice, i.Quantity })
            .ToListAsync();

        var vm = new ReportsVm
        {
            Last30Days = days,
            Revenue30 = recent.Sum(o => o.Total),
            Orders30 = recent.Count,
            ByCategory = lines.GroupBy(l => l.Category)
                .Select(g => new NamedTotalVm { Name = g.Key, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.UnitPrice * x.Quantity) })
                .OrderByDescending(x => x.Revenue).ToList(),
            TopProducts = lines.GroupBy(l => l.ProductName)
                .Select(g => new NamedTotalVm { Name = g.Key, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.UnitPrice * x.Quantity) })
                .OrderByDescending(x => x.Quantity).Take(10).ToList()
        };
        return View(vm);
    }
}
