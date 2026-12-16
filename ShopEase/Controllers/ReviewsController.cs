using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly AppDbContext _db;
    public ReviewsController(AppDbContext db) => _db = db;

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int productId, int rating, string? comment)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        if (rating < 1 || rating > 5)
        {
            TempData["Error"] = "Rating 1 se 5 ke beech honi chahiye.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }
        if (comment?.Length > 1000) comment = comment[..1000];

        var purchased = await _db.OrderItems.AnyAsync(i =>
            i.ProductId == productId && i.Order.UserId == userId && i.Order.Status != OrderStatus.Cancelled);
        if (!purchased)
        {
            TempData["Error"] = "Review sirf wo customer de sakta hai jis ne ye product order kiya ho.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId);
        if (review == null)
            _db.Reviews.Add(new Review { ProductId = productId, UserId = userId, Rating = rating, Comment = comment });
        else
        {
            review.Rating = rating; review.Comment = comment; review.CreatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Review ka shukriya!";
        return RedirectToAction("Details", "Products", new { id = productId });
    }
}
