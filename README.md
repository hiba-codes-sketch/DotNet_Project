# ShopEase – ASP.NET Core MVC E-Commerce (University Project)

Online store jahan customers products browse karte hain, cart mein add karte hain, Cash on Delivery se order karte hain,
aur admin products, stock, orders, customers aur reports manage karta hai.

**Tech:** C#, ASP.NET Core MVC (.NET 10), SQL Server, Entity Framework Core (Code First), ASP.NET Core Identity, Bootstrap 5, Docker.

## Docker se chalayein (sab se aasan)

1. Docker Desktop install karein aur usay start karein.
2. Is folder mein PowerShell kholein. Set strong, unique passwords in the current shell (do not commit them), then start Compose:

```powershell
$env:SHOP_EASE_SA_PASSWORD = Read-Host "Enter a strong SQL Server SA password"
$env:SHOP_EASE_ADMIN_EMAIL = "admin@your-domain.invalid"
$env:SHOP_EASE_ADMIN_PASSWORD = Read-Host "Enter a strong initial admin password"
docker compose up --build
```

3. Pehli dafa 3-6 minute lagte hain (images download + build). Jab logs mein `Now listening on: http://[::]:8080` aa jaye:
   **http://localhost:8080** browser mein kholein.

Admin seeding requires `SHOP_EASE_ADMIN_PASSWORD`; the project has no default admin password. The SQL and admin passwords are passed through environment variables and are not stored in Compose or source files.
If you use an `.env` file instead, keep it local and never commit it (it is ignored by Git).

Band karne ke liye `Ctrl+C`, phir `docker compose down`. Data bachane ke liye volumes rehte hain.
`docker compose down -v` deletes the database and uploaded-image volumes; do not run it unless you intentionally want to permanently delete that data.

> Docker Desktop ko kam az kam **2 GB RAM** dein (SQL Server ko chahiye). Settings -> Resources.

## Login accounts (automatically ban jate hain)

Initial admin credentials are provided through the environment variables above. Naya customer Sign up se ban sakta hai.

## Visual Studio se chalayein (bina Docker)

1. `ShopEase.sln` Visual Studio mein kholein.
2. `ShopEase/appsettings.json` mein connection string LocalDB use karti hai (VS ke saath aata hai). SQL Server Express ho to server name badal dein. Fresh database ke liye `Bootstrap__AdminPassword` environment variable set karein; existing accounts and data are not removed.
3. F5 dabayein. App start par database khud ban jata hai aur sample data aa jata hai.

### EF Core migrations (optional, project report ke liye acha)

App abhi migrations na hon to `EnsureCreated` se tables banati hai. Migrations banane ke liye Package Manager Console:

```powershell
Add-Migration InitialCreate
Update-Database
```

Migration folder bannay ke baad app khud `Migrate()` chalane lagti hai.

## Features

**Customer:** register/login/logout, profile aur password change, address book (add/edit/delete), product search + category/price filter + price sort + pagination,
product details, cart (add/update/remove), checkout (Cash on Delivery), order history, order tracking aur cancel (Pending order), reviews aur ratings (sirf wo jis ne product order kiya ho).

**Admin:** dashboard (revenue, orders, low stock), products CRUD + image upload + quick stock update, categories CRUD, orders list/filter + status update,
customers list + block/unblock, sales reports (last 30 days, category wise, top products).

## Project structure

```
ShopEase/
  Models/          database entities (Product, Order, ...)
  Configurations/  EF Core Fluent API rules, roles, shop settings
  Data/            AppDbContext, DbInitializer (seed data)
  Services/        business logic (CartService, OrderService)
  ViewModels/      forms aur pages ke liye data classes
  Controllers/     request handling
  Views/           Razor pages (HTML)
  wwwroot/         css, js, product images
tools/make_images.py   product SVG images generate karne ki script
Dockerfile, docker-compose.yml
```

## Security notes

- Passwords ASP.NET Core Identity hash karti hai (kabhi plain text nahi).
- Admin pages `[Authorize(Roles = "Admin")]` se protected hain.
- Har POST form mein anti-forgery token hai (CSRF se bachao).
- Price aur order total hamesha server par calculate hote hain.
- Stock check order ke waqt transaction ke andar hota hai; cancel par stock wapas aata hai.
- Card ki koi maloomat store nahi hoti (sirf Cash on Delivery).
- Uploads sirf JPG/PNG/WEBP/GIF, max 2MB.
- Compose requires strong passwords from environment variables; never place production credentials in tracked files.

## Product images

Images SVG illustrations hain (`wwwroot/images/products`). Asli photos chahiye to admin panel -> Products -> Edit se upload karein,
ya `DbInitializer.cs` mein `ImageUrl` badal dein.

## Automated tests

The solution includes an xUnit integration-test project. Tests host the MVC application with an isolated in-memory SQLite database and do not connect to or reset your configured SQL Server database.

```powershell
dotnet restore .\ShopEase.sln
dotnet build .\ShopEase.sln
dotnet test .\ShopEase.sln
```

## Azure deployment readiness and exact deployment steps

Deployment is not performed by this project setup; get approval before publishing or deploying.

1. Create an Azure SQL logical server and database. Restrict its firewall to the App Service outbound access or use private networking; do not allow unrestricted public access.
2. Create an App Service configured for .NET 10 (or an Azure Container Registry + Linux Web App for Containers using this Dockerfile).
3. Configure these App Service environment settings: `ConnectionStrings__DefaultConnection`, `Bootstrap__AdminEmail`, `Bootstrap__AdminPassword`, and `ASPNETCORE_ENVIRONMENT=Production`. Store secrets in Key Vault references or protected App Service settings.
4. Configure persistent storage for Data Protection keys (`DataProtection__KeysPath`) and uploaded product files, or move these assets to durable cloud storage before scaling out.
5. Apply EF Core migrations through a controlled release step using `dotnet ef database update` with the production connection string supplied securely. Back up the database first; do not use `EnsureCreated` against a database managed by migrations.
6. Publish the container or app package to the approved Azure resource, verify health and customer/admin access, and monitor logs. No deployment is run as part of this QA task.

## Visual Studio 2026 and Git

The solution targets .NET 10 and can be opened in Visual Studio 2026 with the ASP.NET and web development workload and .NET 10 SDK installed. Run the tests from Test Explorer or `dotnet test`.

The Git ignore file excludes build outputs, local settings, `.env`, secrets, and uploaded product images. Review `git status` and scan for credentials before committing. Do not push without explicit approval.

## GitHub par upload

```powershell
git init
git add .
git commit -m "Initial commit: ShopEase e-commerce"
git branch -M main
git remote add origin https://github.com/<username>/ShopEase.git
git push -u origin main
```
