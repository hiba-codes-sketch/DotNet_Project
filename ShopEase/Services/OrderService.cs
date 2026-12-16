using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopEase.Configurations;
using ShopEase.Data;
using ShopEase.Models;

namespace ShopEase.Services;

public record ShippingInfo(string FullName, string Street, string City, string Phone);

public interface IOrderService
{
    Task<(Order? Order, string? Error)> PlaceOrderAsync(string userId, ShippingInfo shipping);
    Task<(bool Ok, string Message)> UpdateStatusAsync(int orderId, OrderStatus newStatus);
    Task<(bool Ok, string Message)> CancelByCustomerAsync(int orderId, string userId);
    (decimal SubTotal, decimal Shipping, decimal Total) CalculateTotals(IEnumerable<CartItem> items);
}

public class OrderService : IOrderService
{
    private readonly AppDbContext _db;
    private readonly ICartService _cart;
    private readonly ShopSettings _settings;

    public OrderService(AppDbContext db, ICartService cart, IOptions<ShopSettings> settings)
    {
        _db = db;
        _cart = cart;
        _settings = settings.Value;
    }

    // Totals hamesha server par calculate hote hain (browser se price kabhi nahi lete)
    public (decimal SubTotal, decimal Shipping, decimal Total) CalculateTotals(IEnumerable<CartItem> items)
    {
        var list = items.ToList();
        var sub = list.Sum(i => i.Product.Price * i.Quantity);
        var ship = list.Count == 0 || sub >= _settings.FreeShippingThreshold ? 0 : _settings.ShippingFee;
        return (sub, ship, sub + ship);
    }

    public async Task<(Order? Order, string? Error)> PlaceOrderAsync(string userId, ShippingInfo shipping)
    {
        var cart = await _cart.GetOrCreateCartAsync(userId);
        if (!cart.Items.Any()) return (null, "Aap ka cart khali hai.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        // Stock ko dobara check karo (kisi aur customer ne beech mein kharid liya ho sakta hai)
        foreach (var item in cart.Items)
        {
            var p = item.Product;
            if (!p.IsActive) return (null, $"\"{p.Name}\" ab available nahi hai. Cart se hata dein.");
            if (item.Quantity > p.StockQuantity)
                return (null, $"\"{p.Name}\" ke sirf {p.StockQuantity} items bache hain.");
        }

        var (sub, ship, total) = CalculateTotals(cart.Items);

        string orderNumber;
        do
        {
            orderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
        }
        while (await _db.Orders.AnyAsync(o => o.OrderNumber == orderNumber));

        var order = new Order
        {
            OrderNumber = orderNumber,
            UserId = userId,
            ShipFullName = shipping.FullName,
            ShipStreet = shipping.Street,
            ShipCity = shipping.City,
            ShipPhone = shipping.Phone,
            SubTotal = sub,
            ShippingFee = ship,
            Total = total,
            Payment = new Payment { Method = PaymentMethod.CashOnDelivery, Amount = total }
        };

        foreach (var item in cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = item.Product.Name,
                UnitPrice = item.Product.Price,
                Quantity = item.Quantity
            });
        }

        foreach (var item in cart.Items)
        {
            var updated = await _db.Products
                .Where(p => p.Id == item.ProductId && p.IsActive && p.StockQuantity >= item.Quantity)
                .ExecuteUpdateAsync(p => p.SetProperty(x => x.StockQuantity, x => x.StockQuantity - item.Quantity));
            if (updated != 1)
            {
                await tx.RollbackAsync();
                return (null, $"\"{item.Product.Name}\" ka stock is order ko place karte waqt change ho gaya.");
            }
        }

        foreach (var item in cart.Items)
        {
            var claimed = await _db.CartItems
                .Where(i => i.Id == item.Id && i.CartId == cart.Id && i.Quantity == item.Quantity)
                .ExecuteDeleteAsync();
            if (claimed != 1)
            {
                await tx.RollbackAsync();
                return (null, "Cart mein tabdeeli hui hai. Checkout dobara check karein.");
            }
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return (order, null);
    }

    public async Task<(bool Ok, string Message)> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _db.Orders
            .Include(o => o.Items).Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return (false, "Order nahi mila.");
        return await ChangeStatusAsync(order, newStatus);
    }

    public async Task<(bool Ok, string Message)> CancelByCustomerAsync(int orderId, string userId)
    {
        var order = await _db.Orders
            .Include(o => o.Items).Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order == null) return (false, "Order nahi mila.");
        if (order.Status != OrderStatus.Pending)
            return (false, "Sirf Pending order cancel ho sakta hai.");
        return await ChangeStatusAsync(order, OrderStatus.Cancelled);
    }

    private async Task<(bool Ok, string Message)> ChangeStatusAsync(Order order, OrderStatus newStatus)
    {
        if (order.Status == OrderStatus.Cancelled || order.Status == OrderStatus.Delivered)
            return (false, $"{order.Status} order ka status change nahi ho sakta.");
        if (newStatus == order.Status)
            return (false, "Order pehle se isi status mein hai.");
        if (newStatus != OrderStatus.Cancelled)
        {
            var next = order.Status switch
            {
                OrderStatus.Pending => OrderStatus.Confirmed,
                OrderStatus.Confirmed => OrderStatus.Processing,
                OrderStatus.Processing => OrderStatus.Shipped,
                OrderStatus.Shipped => OrderStatus.Delivered,
                _ => (OrderStatus?)null
            };
            if (next != newStatus)
                return (false, "Status sirf us ke agle valid stage par ya Cancelled par ja sakta hai.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        var oldStatus = order.Status;
        var claimed = await _db.Orders
            .Where(o => o.Id == order.Id && o.Status == oldStatus)
            .ExecuteUpdateAsync(o => o.SetProperty(x => x.Status, newStatus));
        if (claimed != 1)
        {
            await tx.RollbackAsync();
            return (false, "Order ka status abhi change hua hai. Page refresh karke dobara try karein.");
        }

        if (newStatus == OrderStatus.Cancelled)
        {
            // Cancel hone par stock wapas inventory mein
            foreach (var item in order.Items)
            {
                var product = await _db.Products.FindAsync(item.ProductId);
                if (product != null) product.StockQuantity += item.Quantity;
            }
            if (order.Payment != null) order.Payment.Status = PaymentStatus.Failed;
        }
        else if (newStatus == OrderStatus.Delivered && order.Payment != null)
        {
            // Cash on Delivery: delivery par payment mil jati hai
            order.Payment.Status = PaymentStatus.Paid;
            order.Payment.PaidAt = DateTime.UtcNow;
        }

        order.Status = newStatus;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, $"Order {order.OrderNumber} ab {newStatus} hai.");
    }
}
