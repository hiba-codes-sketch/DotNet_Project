using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopEase.Configurations;
using ShopEase.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ShopEase.Data;

public static class DbInitializer
{
    private static async Task BaselineExistingCreatedDatabaseAsync(AppDbContext db)
    {
        var migrations = db.Database.GetMigrations().ToArray();
        if (migrations.Length == 0) return;

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
        if (pending.Length == 0) return;

        var hasUsersTable = await db.Database
            .SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'[dbo].[AspNetUsers]', 'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
            .SingleAsync() == 1;
        if (!hasUsersTable) return;

        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NULL
            BEGIN
                CREATE TABLE [__EFMigrationsHistory] (
                    [MigrationId] nvarchar(150) NOT NULL,
                    [ProductVersion] nvarchar(32) NOT NULL,
                    CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
                );
            END
            """);

        foreach (var migration in migrations)
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                IF NOT EXISTS (
                    SELECT 1 FROM [__EFMigrationsHistory]
                    WHERE [MigrationId] = {migration}
                )
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES ({migration}, '10.0.0');
                """);
        }
    }

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        // Docker mein SQL Server ko start hone mein thora time lagta hai, isliye retry
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (db.Database.GetMigrations().Any())
                {
                    await BaselineExistingCreatedDatabaseAsync(db);
                    await db.Database.MigrateAsync();
                }
                else
                    await db.Database.EnsureCreatedAsync(); // warna model se direct tables
                break;
            }
            catch (Exception ex) when (attempt < 40)
            {
                logger.LogWarning("Database abhi ready nahi ({Attempt}/40): {Message}", attempt, ex.Message);
                await Task.Delay(3000);
            }
        }

        await SeedRolesAndUsersAsync(sp, logger);
        await SeedCatalogAsync(db);
    }

    private static async Task SeedRolesAndUsersAsync(IServiceProvider sp, ILogger logger)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = sp.GetRequiredService<IConfiguration>();

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Customer })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        var adminEmail = configuration["Bootstrap:AdminEmail"] ?? "admin@shopease.com";
        var adminPassword = configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword))
            logger.LogInformation("Initial admin seeding is disabled. Configure Bootstrap:AdminPassword to seed an admin account.");
        else
            await EnsureUserAsync(users, adminEmail, adminPassword, "Store Admin", AppRoles.Admin);
    }

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> users, string email, string password, string name, string role)
    {
        var user = await users.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true, FullName = name,
                Profile = new CustomerProfile()
            };
            var createResult = await users.CreateAsync(user, password);
            if (!createResult.Succeeded)
                throw new InvalidOperationException($"Could not create the configured initial {role} account: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
        }

        if (!await users.IsInRoleAsync(user, role))
        {
            var roleResult = await users.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Could not assign the configured initial account to {role}: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }
    }

    private static async Task SeedCatalogAsync(AppDbContext db)
    {
        if (await db.Categories.AnyAsync()) return;

        var electronics = new Category { Name = "Electronics", Description = "Phones, laptops, audio and wearables" };
        var fashion = new Category { Name = "Fashion", Description = "Clothing, shoes and bags" };
        var home = new Category { Name = "Home & Kitchen", Description = "Appliances and everyday home items" };
        var sports = new Category { Name = "Sports & Fitness", Description = "Gear for training and play" };
        db.Categories.AddRange(electronics, fashion, home, sports);

        Product P(string name, Category c, decimal price, int stock, string img, string desc) => new()
        {
            Name = name, Category = c, Price = price, StockQuantity = stock,
            ImageUrl = $"/images/products/{img}.svg", Description = desc
        };

        db.Products.AddRange(
            P("Smartphone X12", electronics, 89999, 25, "phone", "6.7-inch AMOLED display, 128GB storage, 50MP triple camera and a battery that lasts all day. Fast charging included."),
            P("ProBook Laptop 15\"", electronics, 189999, 12, "laptop", "15.6-inch Full HD screen, 16GB RAM and 512GB SSD. A reliable machine for study, coding and everyday work."),
            P("Wireless Headphones", electronics, 12999, 40, "headphones", "Over-ear Bluetooth headphones with active noise cancellation and 30 hours of playback."),
            P("Smart Watch Series 5", electronics, 24999, 30, "watch", "Heart-rate tracking, sleep monitoring, GPS and water resistance. Works with Android and iOS."),
            P("Bluetooth Speaker", electronics, 7499, 50, "speaker", "Portable speaker with deep bass, 12 hours of battery and a splash-proof body."),
            P("Classic Denim Jacket", fashion, 5999, 35, "jacket", "A timeless denim jacket in a comfortable regular fit. Pairs with almost everything."),
            P("Running Sneakers", fashion, 8999, 45, "sneaker", "Lightweight breathable mesh with a cushioned sole built for long runs and long days."),
            P("Cotton Polo T-Shirt", fashion, 1999, 100, "tshirt", "Soft 100% cotton polo with a relaxed collar. Machine washable."),
            P("Leather Backpack", fashion, 6499, 20, "backpack", "Durable backpack with a padded laptop sleeve, two zip pockets and adjustable straps."),
            P("Electric Kettle 1.7L", home, 3499, 60, "kettle", "Fast-boil stainless steel kettle with auto shut-off and boil-dry protection."),
            P("Ceramic Mug Set (2 pcs)", home, 1799, 80, "mug", "Glazed ceramic mugs, 350ml each. Microwave and dishwasher safe."),
            P("Bedside Table Lamp", home, 2999, 40, "lamp", "Warm-light lamp with a fabric shade and a sturdy metal base."),
            P("Air Fryer 4L", home, 14999, 15, "airfryer", "Cook crispy food with up to 80% less oil. Digital timer and adjustable temperature."),
            P("Yoga Mat 6mm", sports, 2499, 70, "yogamat", "Non-slip, extra-thick mat that supports your joints. Comes with a carry strap."),
            P("Dumbbell Set 10kg", sports, 4999, 25, "dumbbell", "Pair of 5kg dumbbells with an anti-roll hexagonal head and a comfortable grip."),
            P("Match Football (Size 5)", sports, 2299, 55, "football", "Machine-stitched size 5 football with a durable outer layer for grass and turf.")
        );

        await db.SaveChangesAsync();
    }
}
