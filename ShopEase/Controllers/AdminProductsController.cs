using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ShopEase.Configurations;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminProductsController : Controller
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const long MaxImageBytes = 2 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AdminProductsController(AppDbContext db, IWebHostEnvironment env) { _db = db; _env = env; }

    public async Task<IActionResult> Index(string? q, int? categoryId)
    {
        IQueryable<Product> query = _db.Products.AsNoTracking().Include(p => p.Category);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(p => p.Name.Contains(q));
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId.Value);

        ViewBag.Q = q;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = await CategoryItemsAsync();
        return View(await query.OrderBy(p => p.Name).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create() =>
        View(new ProductFormVm { Categories = await CategoryItemsAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormVm vm)
    {
        await ValidateImageAsync(vm);
        if (!ModelState.IsValid) { vm.Categories = await CategoryItemsAsync(); return View(vm); }

        var product = new Product
        {
            Name = vm.Name, Description = vm.Description, Price = vm.Price,
            StockQuantity = vm.StockQuantity, CategoryId = vm.CategoryId, IsActive = vm.IsActive
        };
        if (vm.ImageFile != null) product.ImageUrl = await SaveImageAsync(vm.ImageFile);

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Product add ho gaya.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        return View(new ProductFormVm
        {
            Id = p.Id, Name = p.Name, Description = p.Description, Price = p.Price,
            StockQuantity = p.StockQuantity, CategoryId = p.CategoryId, IsActive = p.IsActive,
            ExistingImageUrl = p.ImageUrl, Categories = await CategoryItemsAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormVm vm)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();

        await ValidateImageAsync(vm);
        if (!ModelState.IsValid)
        {
            vm.Id = id; vm.ExistingImageUrl = p.ImageUrl; vm.Categories = await CategoryItemsAsync();
            return View(vm);
        }

        p.Name = vm.Name; p.Description = vm.Description; p.Price = vm.Price;
        p.StockQuantity = vm.StockQuantity; p.CategoryId = vm.CategoryId; p.IsActive = vm.IsActive;

        if (vm.ImageFile != null)
        {
            DeleteUploadedImage(p.ImageUrl);
            p.ImageUrl = await SaveImageAsync(vm.ImageFile);
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Product update ho gaya.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStock(int id, int stock)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        if (stock < 0 || stock > 100000)
        {
            TempData["Error"] = "Stock 0 se 100000 ke beech hona chahiye.";
            return RedirectToAction(nameof(Index));
        }
        p.StockQuantity = stock;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"\"{p.Name}\" ka stock {stock} kar diya.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();

        if (await _db.OrderItems.AnyAsync(i => i.ProductId == id))
        {
            // Purane orders mein ye product hai, isliye delete ki bajaye hide karte hain
            p.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Is product ke orders maujood hain, isliye isay inactive kar diya (delete nahi).";
        }
        else
        {
            DeleteUploadedImage(p.ImageUrl);
            _db.Products.Remove(p);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Product delete ho gaya.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- helpers
    private async Task<List<SelectListItem>> CategoryItemsAsync() =>
        await _db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();

    private async Task ValidateImageAsync(ProductFormVm vm)
    {
        if (vm.ImageFile == null) return;
        var ext = Path.GetExtension(vm.ImageFile.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            ModelState.AddModelError(nameof(vm.ImageFile), "Sirf JPG, PNG, WEBP ya GIF image upload karein.");
        else if (vm.ImageFile.Length > MaxImageBytes)
            ModelState.AddModelError(nameof(vm.ImageFile), "Image 2MB se choti honi chahiye.");
        else if (!vm.ImageFile.ContentType.StartsWith("image/"))
            ModelState.AddModelError(nameof(vm.ImageFile), "Ye file image nahi hai.");
        else if (!await HasValidImageSignatureAsync(vm.ImageFile))
            ModelState.AddModelError(nameof(vm.ImageFile), "Uploaded file ki contents valid image nahi hain.");
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file)
    {
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length));

        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return true;
        if (read >= 8 &&
            header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            return true;
        if (read >= 6 && (
            header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
            header[3] == (byte)'8' && (header[4] == (byte)'7' || header[4] == (byte)'9') && header[5] == (byte)'a'))
            return true;
        return read >= 12 &&
            header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
            header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P';
    }

    private async Task<string> SaveImageAsync(IFormFile file)
    {
        var folder = Path.Combine(_env.WebRootPath, "images", "products");
        Directory.CreateDirectory(folder);
        // "u_" prefix: sirf upload ki hui images delete hoti hain, seed images safe rehti hain
        var name = $"u_{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = System.IO.File.Create(Path.Combine(folder, name));
        await file.CopyToAsync(stream);
        return $"/images/products/{name}";
    }

    private void DeleteUploadedImage(string? url)
    {
        if (string.IsNullOrEmpty(url)) return;
        var fileName = Path.GetFileName(url);
        if (!fileName.StartsWith("u_")) return;
        var path = Path.Combine(_env.WebRootPath, "images", "products", fileName);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
    }
}
