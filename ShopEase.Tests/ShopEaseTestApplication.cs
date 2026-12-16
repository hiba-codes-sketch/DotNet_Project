using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ShopEase.Configurations;
using ShopEase.Controllers;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.Services;
using Xunit;

namespace ShopEase.Tests;

internal sealed class ShopEaseTestApplication : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly TestServer _server;
    private readonly HttpClient _client;
    private readonly CookieHandler _cookieHandler;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

    private ShopEaseTestApplication(WebApplication app, TestServer server, Microsoft.Data.Sqlite.SqliteConnection connection)
    {
        _app = app;
        _server = server;
        _connection = connection;
        _cookieHandler = new CookieHandler(server.CreateHandler());
        _client = new HttpClient(_cookieHandler) { BaseAddress = new Uri("http://localhost") };
    }

    public HttpClient Client => _client;
    public int CategoryId { get; private set; }
    public int LampId { get; private set; }
    public int PhoneId { get; private set; }

    public static async Task<ShopEaseTestApplication> StartAsync()
    {
        var contentRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../ShopEase"));
        var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing",
            ContentRootPath = contentRoot,
            WebRootPath = Path.Combine(contentRoot, "wwwroot")
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 6;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.User.RequireUniqueEmail = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
        });
        builder.Services.Configure<ShopSettings>(options =>
        {
            options.ShippingFee = 200;
            options.FreeShippingThreshold = 5000;
        });
        builder.Services.AddScoped<ICartService, CartService>();
        builder.Services.AddScoped<IOrderService, OrderService>();
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(HomeController).Assembly);

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
        await app.StartAsync();

        var testApp = new ShopEaseTestApplication(app, app.GetTestServer(), connection);
        await testApp.InitializeDatabaseAsync();
        return testApp;
    }

    public async Task LoginAsync(string email, string password)
    {
        var loginPage = await Client.GetAsync("/Account/Login");
        var token = await GetAntiForgeryTokenAsync(loginPage);
        var response = await Client.PostAsync("/Account/Login", Form(
            ("Email", email),
            ("Password", password),
            ("RememberMe", "false"),
            ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    public async Task<string> GetAntiForgeryTokenAsync(HttpResponseMessage response)
    {
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success,
            $"Anti-forgery token was not rendered. HTTP {(int)response.StatusCode}; HTML: {html[..Math.Min(html.Length, 400)]}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    public async Task<HttpResponseMessage> PostWithTokenAsync(string path, string tokenPath, params (string Key, string Value)[] fields)
    {
        var page = await Client.GetAsync(tokenPath);
        var token = await GetAntiForgeryTokenAsync(page);
        return await Client.PostAsync(path, Form(fields.Append(("__RequestVerificationToken", token)).ToArray()));
    }

    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        using var scope = _app.Services.CreateScope();
        return await action(scope.ServiceProvider);
    }

    public static FormUrlEncodedContent Form(params (string Key, string Value)[] fields) =>
        new(fields.Select(field => new KeyValuePair<string, string>(field.Key, field.Value)));

    private async Task InitializeDatabaseAsync()
    {
        await InScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();

            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var role in new[] { AppRoles.Admin, AppRoles.Customer })
                await roles.CreateAsync(new IdentityRole(role));

            var customer = new ApplicationUser
            {
                UserName = "customer@test.invalid",
                Email = "customer@test.invalid",
                EmailConfirmed = true,
                FullName = "Test Customer",
                Profile = new CustomerProfile()
            };
            Assert.True((await userManager.CreateAsync(customer, "Test123!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(customer, AppRoles.Customer)).Succeeded);

            var admin = new ApplicationUser
            {
                UserName = "admin@test.invalid",
                Email = "admin@test.invalid",
                EmailConfirmed = true,
                FullName = "Test Admin",
                Profile = new CustomerProfile()
            };
            Assert.True((await userManager.CreateAsync(admin, "Test123!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(admin, AppRoles.Admin)).Succeeded);

            var category = new Category { Name = "Test Category" };
            var lamp = new Product
            {
                Name = "Test Lamp",
                Description = "A desk lamp",
                Price = 300,
                StockQuantity = 3,
                Category = category
            };
            var phone = new Product
            {
                Name = "Test Phone",
                Description = "A mobile phone",
                Price = 6000,
                StockQuantity = 1,
                Category = category
            };
            db.Products.AddRange(lamp, phone);
            await db.SaveChangesAsync();
            CategoryId = category.Id;
            LampId = lamp.Id;
            PhoneId = phone.Id;
            return true;
        });
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        _cookieHandler.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
        _server.Dispose();
        await _connection.DisposeAsync();
    }

    private sealed class CookieHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        private readonly CookieContainer _cookies = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri is not null)
            {
                var header = _cookies.GetCookieHeader(request.RequestUri);
                if (!string.IsNullOrEmpty(header))
                    request.Headers.Add("Cookie", header);
            }

            var response = await base.SendAsync(request, cancellationToken);
            if (request.RequestUri is not null && response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                foreach (var value in values)
                    _cookies.SetCookies(request.RequestUri, value);
            }
            return response;
        }
    }
}
