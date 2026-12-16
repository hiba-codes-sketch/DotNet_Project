using Microsoft.EntityFrameworkCore;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Services;

public interface ICartService
{
    Task<Cart> GetOrCreateCartAsync(string userId);
    Task<int> CountAsync(string userId);
    Task<(bool Ok, string Message)> AddAsync(string userId, int productId, int quantity);
    Task<(bool Ok, string Message)> UpdateAsync(string userId, int cartItemId, int quantity);
    Task RemoveAsync(string userId, int cartItemId);
}

public class CartService : ICartService
{
    private readonly AppDbContext _db;
    public CartService(AppDbContext db) => _db = db;

    public async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart == null)
        {
            cart = new Cart { UserId = userId };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    public async Task<int> CountAsync(string userId) =>
        await _db.CartItems.Where(i => i.Cart.UserId == userId).SumAsync(i => (int?)i.Quantity) ?? 0;

    public async Task<(bool Ok, string Message)> AddAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1) quantity = 1;

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
        if (product == null) return (false, "Product nahi mila.");
        if (product.StockQuantity <= 0) return (false, "Ye product abhi stock mein nahi hai.");

        var cart = await GetOrCreateCartAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var newQty = (item?.Quantity ?? 0) + quantity;

        if (newQty > product.StockQuantity)
            return (false, $"Sirf {product.StockQuantity} items stock mein hain.");

        if (item == null)
            _db.CartItems.Add(new CartItem { CartId = cart.Id, ProductId = productId, Quantity = newQty });
        else
            item.Quantity = newQty;

        await _db.SaveChangesAsync();
        return (true, $"\"{product.Name}\" cart mein add ho gaya.");
    }

    public async Task<(bool Ok, string Message)> UpdateAsync(string userId, int cartItemId, int quantity)
    {
        var item = await _db.CartItems
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart.UserId == userId);
        if (item == null) return (false, "Cart item nahi mila.");

        if (quantity < 1)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            return (true, "Item cart se hata diya.");
        }

        if (quantity > item.Product.StockQuantity)
            return (false, $"Sirf {item.Product.StockQuantity} items stock mein hain.");

        item.Quantity = quantity;
        await _db.SaveChangesAsync();
        return (true, "Cart update ho gaya.");
    }

    public async Task RemoveAsync(string userId, int cartItemId)
    {
        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart.UserId == userId);
        if (item == null) return;
        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
    }
}
