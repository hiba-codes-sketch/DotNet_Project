using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.Services;
using Xunit;

namespace ShopEase.Tests;

public sealed class CommerceWorkflowTests
{
    [Fact]
    public async Task RegistrationRejectsInvalidPassword_AndValidCustomerCanLogIn()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        var page = await app.Client.GetAsync("/Account/Register");
        var token = await app.GetAntiForgeryTokenAsync(page);

        var invalid = await app.Client.PostAsync("/Account/Register", ShopEaseTestApplication.Form(
            ("FullName", "New Customer"),
            ("Email", "newcustomer@test.invalid"),
            ("Password", "weak"),
            ("ConfirmPassword", "weak"),
            ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        Assert.Contains("password", await invalid.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var validPage = await app.Client.GetAsync("/Account/Register");
        var validToken = await app.GetAntiForgeryTokenAsync(validPage);
        var valid = await app.Client.PostAsync("/Account/Register", ShopEaseTestApplication.Form(
            ("FullName", "New Customer"),
            ("Email", "newcustomer@test.invalid"),
            ("Password", "Valid123"),
            ("ConfirmPassword", "Valid123"),
            ("__RequestVerificationToken", validToken)));
        Assert.Equal(HttpStatusCode.Redirect, valid.StatusCode);

        var protectedPage = await app.Client.GetAsync("/Orders");
        Assert.Equal(HttpStatusCode.OK, protectedPage.StatusCode);

        var logout = await app.PostWithTokenAsync("/Account/Logout", "/Account/Profile");
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        await app.LoginAsync("newcustomer@test.invalid", "Valid123");
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/Account/Profile")).StatusCode);
    }

    [Fact]
    public async Task ProductSearchFiltersAndAdminCanCreateProduct()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        var search = await app.Client.GetAsync("/Products?q=Lamp");
        Assert.Equal(HttpStatusCode.OK, search.StatusCode);
        var resultHtml = await search.Content.ReadAsStringAsync();
        Assert.Contains("Test Lamp", resultHtml);
        Assert.DoesNotContain("Test Phone", resultHtml);

        await app.LoginAsync("admin@test.invalid", "Test123!");
        var response = await app.PostWithTokenAsync("/AdminProducts/Create", "/AdminProducts/Create",
            ("Name", "New Admin Product"),
            ("Description", "Created in an integration test"),
            ("Price", "1250"),
            ("StockQuantity", "8"),
            ("CategoryId", app.CategoryId.ToString()),
            ("IsActive", "true"));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var productId = await app.InScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Products
                .Where(product => product.Name == "New Admin Product")
                .Select(product => product.Id).SingleAsync());
        var edit = await app.PostWithTokenAsync($"/AdminProducts/Edit/{productId}", $"/AdminProducts/Edit/{productId}",
            ("Id", productId.ToString()),
            ("Name", "Edited Admin Product"),
            ("Description", "Updated in an integration test"),
            ("Price", "1350"),
            ("StockQuantity", "9"),
            ("CategoryId", app.CategoryId.ToString()),
            ("IsActive", "true"));
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);

        var updated = await app.InScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Products
                .AnyAsync(product => product.Id == productId && product.Name == "Edited Admin Product" && product.Price == 1350));
        Assert.True(updated);

        var delete = await app.PostWithTokenAsync($"/AdminProducts/Delete/{productId}", "/AdminProducts");
        Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
        var found = await app.InScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Products
                .AnyAsync(product => product.Id == productId));
        Assert.False(found);
    }

    [Fact]
    public async Task CartRejectsInsufficientStockAndTotalsUseServerPrices()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        await app.LoginAsync("customer@test.invalid", "Test123!");

        var rejected = await app.PostWithTokenAsync("/Cart/Add", "/Cart",
            ("productId", app.LampId.ToString()),
            ("quantity", "4"));
        Assert.Equal(HttpStatusCode.Redirect, rejected.StatusCode);

        var cartServiceResult = await app.InScopeAsync(async services =>
        {
            var cart = services.GetRequiredService<ICartService>();
            var userId = await GetCustomerIdAsync(services);
            var added = await cart.AddAsync(userId, app.LampId, 2);
            var cartItemId = await services.GetRequiredService<AppDbContext>().CartItems
                .Where(item => item.ProductId == app.LampId && item.Cart.UserId == userId)
                .Select(item => item.Id).SingleAsync();
            var rejectedUpdate = await cart.UpdateAsync(userId, cartItemId, 4);
            return (Added: added.Ok, RejectedUpdate: rejectedUpdate.Ok);
        });
        Assert.True(cartServiceResult.Added);
        Assert.False(cartServiceResult.RejectedUpdate);

        var cartPage = await app.Client.GetAsync("/Cart");
        var cartHtml = await cartPage.Content.ReadAsStringAsync();
        Assert.Contains("600", cartHtml);

        var totals = await app.InScopeAsync(services =>
        {
            var orderService = services.GetRequiredService<IOrderService>();
            var line = new CartItem
            {
                Quantity = 2,
                Product = new Product { Name = "Price is from database", Price = 300 }
            };
            return Task.FromResult(orderService.CalculateTotals(new[] { line }));
        });
        Assert.Equal(600m, totals.SubTotal);
        Assert.Equal(200m, totals.Shipping);
        Assert.Equal(800m, totals.Total);

        var freeShipping = await app.InScopeAsync(services =>
        {
            var orderService = services.GetRequiredService<IOrderService>();
            var line = new CartItem { Quantity = 1, Product = new Product { Name = "Threshold", Price = 5000 } };
            return Task.FromResult(orderService.CalculateTotals(new[] { line }));
        });
        Assert.Equal(0m, freeShipping.Shipping);
        Assert.Equal(5000m, freeShipping.Total);
    }

    [Fact]
    public async Task CheckoutRejectsMissingDeliveryFieldsWithoutCreatingOrderOrAddress()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        await app.LoginAsync("customer@test.invalid", "Test123!");
        await app.PostWithTokenAsync("/Cart/Add", "/Cart",
            ("productId", app.LampId.ToString()),
            ("quantity", "1"));

        var checkout = await app.Client.GetAsync("/Checkout");
        var token = await app.GetAntiForgeryTokenAsync(checkout);
        var response = await app.Client.PostAsync("/Checkout", ShopEaseTestApplication.Form(
            ("SelectedAddressId", "0"),
            ("FullName", "Test Customer"),
            ("Street", "12 Test Street"),
            ("City", "Test City"),
            ("Phone", ""),
            ("__RequestVerificationToken", token)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Phone number", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        var state = await app.InScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            return new
            {
                Orders = await db.Orders.CountAsync(),
                Addresses = await db.Addresses.CountAsync(),
                CartItems = await db.CartItems.CountAsync()
            };
        });
        Assert.Equal(0, state.Orders);
        Assert.Equal(0, state.Addresses);
        Assert.Equal(1, state.CartItems);
    }

    [Fact]
    public async Task CheckoutRechecksStockAndLeavesCartWhenStockIsInsufficient()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        await app.LoginAsync("customer@test.invalid", "Test123!");
        await app.PostWithTokenAsync("/Cart/Add", "/Cart",
            ("productId", app.LampId.ToString()),
            ("quantity", "2"));
        await app.InScopeAsync(async services =>
        {
            await services.GetRequiredService<AppDbContext>().Products
                .Where(product => product.Id == app.LampId)
                .ExecuteUpdateAsync(product => product.SetProperty(p => p.StockQuantity, 1));
            return true;
        });

        var checkout = await app.Client.GetAsync("/Checkout");
        var token = await app.GetAntiForgeryTokenAsync(checkout);
        var response = await app.Client.PostAsync("/Checkout", ShopEaseTestApplication.Form(
            ("SelectedAddressId", "0"),
            ("FullName", "Test Customer"),
            ("Street", "12 Test Street"),
            ("City", "Test City"),
            ("Phone", "03001234567"),
            ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var state = await app.InScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            return new
            {
                Orders = await db.Orders.CountAsync(),
                Addresses = await db.Addresses.CountAsync(),
                Stock = await db.Products.Where(product => product.Id == app.LampId).Select(product => product.StockQuantity).SingleAsync(),
                QuantityInCart = await db.CartItems.Select(item => item.Quantity).SingleAsync()
            };
        });
        Assert.Equal(0, state.Orders);
        Assert.Equal(0, state.Addresses);
        Assert.Equal(1, state.Stock);
        Assert.Equal(2, state.QuantityInCart);
    }

    [Fact]
    public async Task CheckoutDuplicateSubmissionCreatesOneOrderAndDeductsStockOnce()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        await app.LoginAsync("customer@test.invalid", "Test123!");

        var add = await app.PostWithTokenAsync("/Cart/Add", "/Cart",
            ("productId", app.LampId.ToString()),
            ("quantity", "2"));
        Assert.Equal(HttpStatusCode.Redirect, add.StatusCode);

        var checkout = await app.Client.GetAsync("/Checkout");
        var token = await app.GetAntiForgeryTokenAsync(checkout);
        var form = ShopEaseTestApplication.Form(
            ("SelectedAddressId", "0"),
            ("FullName", "Test Customer"),
            ("Street", "12 Test Street"),
            ("City", "Test City"),
            ("Phone", "03001234567"),
            ("Total", "0"),
            ("SubTotal", "0"),
            ("__RequestVerificationToken", token));
        var first = await app.Client.PostAsync("/Checkout", form);
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);

        var replay = await app.Client.PostAsync("/Checkout", ShopEaseTestApplication.Form(
            ("SelectedAddressId", "0"),
            ("FullName", "Test Customer"),
            ("Street", "12 Test Street"),
            ("City", "Test City"),
            ("Phone", "03001234567"),
            ("Total", "0"),
            ("SubTotal", "0"),
            ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, replay.StatusCode);

        var persisted = await app.InScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            return new
            {
                OrderCount = await db.Orders.CountAsync(),
                Total = await db.Orders.Select(order => order.Total).SingleAsync(),
                Stock = await db.Products.Where(p => p.Id == app.LampId).Select(p => p.StockQuantity).SingleAsync(),
                CartCount = await db.CartItems.CountAsync()
            };
        });
        Assert.Equal(1, persisted.OrderCount);
        Assert.Equal(800m, persisted.Total);
        Assert.Equal(1, persisted.Stock);
        Assert.Equal(0, persisted.CartCount);
        Assert.Equal(1, await app.InScopeAsync(services =>
            services.GetRequiredService<AppDbContext>().Addresses.CountAsync()));
    }

    [Fact]
    public async Task InvalidStatusIsRejectedAndCancellationRestoresInventory()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        await app.LoginAsync("customer@test.invalid", "Test123!");
        await app.PostWithTokenAsync("/Cart/Add", "/Cart",
            ("productId", app.LampId.ToString()),
            ("quantity", "1"));

        var checkout = await app.Client.GetAsync("/Checkout");
        var token = await app.GetAntiForgeryTokenAsync(checkout);
        await app.Client.PostAsync("/Checkout", ShopEaseTestApplication.Form(
            ("SelectedAddressId", "0"),
            ("FullName", "Test Customer"),
            ("Street", "12 Test Street"),
            ("City", "Test City"),
            ("Phone", "03001234567"),
            ("__RequestVerificationToken", token)));

        var orderId = await app.InScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Orders.Select(order => order.Id).SingleAsync());

        await app.LoginAsync("admin@test.invalid", "Test123!");
        var invalidTransition = await app.PostWithTokenAsync($"/AdminOrders/UpdateStatus?id={orderId}", $"/AdminOrders/Details/{orderId}",
            ("id", orderId.ToString()),
            ("status", nameof(OrderStatus.Processing)));
        Assert.Equal(HttpStatusCode.Redirect, invalidTransition.StatusCode);

        var statusAfterInvalid = await app.InScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Orders
                .Where(order => order.Id == orderId).Select(order => order.Status).SingleAsync());
        Assert.Equal(OrderStatus.Pending, statusAfterInvalid);

        var confirm = await app.PostWithTokenAsync($"/AdminOrders/UpdateStatus?id={orderId}", $"/AdminOrders/Details/{orderId}",
            ("id", orderId.ToString()),
            ("status", nameof(OrderStatus.Confirmed)));
        Assert.Equal(HttpStatusCode.Redirect, confirm.StatusCode);

        var cancel = await app.PostWithTokenAsync($"/AdminOrders/UpdateStatus?id={orderId}", $"/AdminOrders/Details/{orderId}",
            ("id", orderId.ToString()),
            ("status", nameof(OrderStatus.Cancelled)));
        Assert.Equal(HttpStatusCode.Redirect, cancel.StatusCode);

        var finalState = await app.InScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            return new
            {
                Status = await db.Orders.Where(order => order.Id == orderId).Select(order => order.Status).SingleAsync(),
                Stock = await db.Products.Where(product => product.Id == app.LampId).Select(product => product.StockQuantity).SingleAsync()
            };
        });
        Assert.Equal(OrderStatus.Cancelled, finalState.Status);
        Assert.Equal(3, finalState.Stock);

        var repeatCancel = await app.PostWithTokenAsync($"/AdminOrders/UpdateStatus?id={orderId}", $"/AdminOrders/Details/{orderId}",
            ("id", orderId.ToString()),
            ("status", nameof(OrderStatus.Cancelled)));
        Assert.Equal(HttpStatusCode.Redirect, repeatCancel.StatusCode);
        Assert.Equal(3, await app.InScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Products
                .Where(product => product.Id == app.LampId).Select(product => product.StockQuantity).SingleAsync()));
    }

    [Fact]
    public async Task ValidStatusTransitionsReachDeliveredAndMarkCodPaid()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        await app.LoginAsync("customer@test.invalid", "Test123!");
        await app.PostWithTokenAsync("/Cart/Add", "/Cart",
            ("productId", app.LampId.ToString()),
            ("quantity", "1"));
        var checkout = await app.Client.GetAsync("/Checkout");
        var token = await app.GetAntiForgeryTokenAsync(checkout);
        await app.Client.PostAsync("/Checkout", ShopEaseTestApplication.Form(
            ("SelectedAddressId", "0"),
            ("FullName", "Test Customer"),
            ("Street", "12 Test Street"),
            ("City", "Test City"),
            ("Phone", "03001234567"),
            ("__RequestVerificationToken", token)));

        var orderId = await app.InScopeAsync(async services =>
            await services.GetRequiredService<AppDbContext>().Orders.Select(order => order.Id).SingleAsync());
        await app.LoginAsync("admin@test.invalid", "Test123!");
        foreach (var status in new[] { OrderStatus.Confirmed, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.Delivered })
        {
            var response = await app.PostWithTokenAsync($"/AdminOrders/UpdateStatus?id={orderId}", $"/AdminOrders/Details/{orderId}",
                ("id", orderId.ToString()),
                ("status", status.ToString()));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        var result = await app.InScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            var order = await db.Orders.Include(o => o.Payment).SingleAsync(o => o.Id == orderId);
            return (
                OrderStatus: order.Status,
                PaymentStatus: order.Payment!.Status,
                Stock: await db.Products.Where(product => product.Id == app.LampId).Select(product => product.StockQuantity).SingleAsync());
        });
        Assert.Equal(OrderStatus.Delivered, result.OrderStatus);
        Assert.Equal(PaymentStatus.Paid, result.PaymentStatus);
        Assert.Equal(2, result.Stock);
    }

    [Fact]
    public async Task AdminRoutesRejectAnonymousAndCustomerUsers()
    {
        await using var app = await ShopEaseTestApplication.StartAsync();
        var anonymous = await app.Client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
        Assert.Contains("/Account/Login", anonymous.Headers.Location!.ToString());

        await app.LoginAsync("customer@test.invalid", "Test123!");
        var customer = await app.Client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, customer.StatusCode);
        Assert.Contains("/Account/AccessDenied", customer.Headers.Location!.ToString());
    }

    private static async Task<string> GetCustomerIdAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync("customer@test.invalid");
        Assert.NotNull(user);
        return user.Id;
    }
}
