using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

public class ProductsController : Controller
{
    private const int PageSize = 8;
    private readonly AppDbContext _db;
    public ProductsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q, int? categoryId, decimal? minPrice, decimal? maxPrice, string? sort, int page = 1)
    {
        IQueryable<Product> query = _db.Products.AsNoTracking()
            .Include(p => p.Category).Include(p => p.Reviews)
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(p => p.Name.Contains(q) || (p.Description != null && p.Description.Contains(q)));
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId.Value);
        if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var vm = new ProductListVm
        {
            Products = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            Q = q, CategoryId = categoryId, MinPrice = minPrice, MaxPrice = maxPrice, Sort = sort,
            Page = page, TotalPages = totalPages, TotalCount = total
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Reviews).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product == null) return NotFound();

        var vm = new ProductDetailsVm
        {
            Product = product,
            Related = await _db.Products.AsNoTracking().Include(p => p.Reviews)
                .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != id)
                .OrderBy(p => p.Id).Take(4).ToListAsync()
        };

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId != null)
        {
            // Review sirf wo de sakta hai jis ne ye product order kiya ho
            vm.CanReview = await _db.OrderItems.AnyAsync(i =>
                i.ProductId == id && i.Order.UserId == userId && i.Order.Status != OrderStatus.Cancelled);
            vm.MyReview = product.Reviews.FirstOrDefault(r => r.UserId == userId);
        }
        return View(vm);
    }
}
