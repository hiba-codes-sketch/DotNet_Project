# ShopEase Requirements Audit

## Audit date

Audit completed before implementation changes.

## 1. Project architecture overview

- Solution: `ShopEase.sln`
- Main project: `ShopEase/ShopEase.csproj`
- Framework: ASP.NET Core MVC on `net10.0`
- Database: SQL Server through Entity Framework Core
- Authentication: ASP.NET Core Identity with role support
- Structure: Models, EF configurations, DbContext, controllers, Razor views, view models, and two application services
- Startup: `ShopEase/Program.cs`
- Seed/runtime setup: `ShopEase/Data/DbInitializer.cs`

The project follows an MVC + service architecture. Controllers contain some appropriate thin orchestration, while cart totals and order business rules are separated into `CartService` and `OrderService`.

## 2. Technologies currently used

| Requirement | Status | Evidence |
|---|---|---|
| C# | PASS | Controller, model, service, and configuration `.cs` files |
| ASP.NET Core MVC .NET 10 | PASS | `ShopEase.csproj` and build succeeded |
| SQL Server | PASS | SQL Server connection and EF SQL Server package |
| Entity Framework Core Code First | PARTIAL | EF model/configuration exists, but no migration files |
| Identity | PASS | `AddIdentity`, `IdentityDbContext<ApplicationUser>`, role seeding |
| HTML/CSS/Bootstrap/Razor | PASS | Razor views, Bootstrap 5, CSS and JavaScript |
| Visual Studio 2026 compatibility | NOT TESTED | The project targets .NET 10, but Visual Studio 2026 was not available in this environment |

## 3. Existing implemented features

### Customer

- Registration, login, logout, password changes, and profile editing: PASS
- Address CRUD and default-address handling: PARTIAL
- Product search, category/price filters, sorting, pagination: PASS
- Product details, stock, images, and ratings: PASS
- Cart add/update/remove: PASS
- Checkout, server-calculated totals, COD: PASS
- Order history/details/status/cancellation: PASS
- Purchase-gated review submission and update: PASS

### Admin

- Role-protected admin dashboard and customer list: PASS
- Product/category CRUD and quick stock update: PASS
- Secure extension/size/type checks for product uploads: PARTIAL
- Order list/details/status updates: PASS
- Inventory deduction/restoration: PASS
- Customer lock/unlock: PASS
- 30-day sales and category/product reports: PARTIAL

### Database and architecture

- Identity, user profile, address, catalog, cart, order, payment, and review entities: PASS
- One-to-many and one-to-one conventions/configurations: PARTIAL
- Decimal precision and unique order/cart/review constraints: PASS
- Dependency injection and asynchronous EF operations: PASS
- Docker support and CI build workflow: PASS

## 4. Requirement status detail

### Customer module

| Requirement | Status | Evidence/notes |
|---|---|---|
| Registration | PASS | `AccountController.Register`, Identity user creation and Customer role |
| Login/logout | PASS | `AccountController.Login/Logout`, lockout and cookie configuration |
| ASP.NET Core Identity | PASS | Identity registration and EF stores in `Program.cs` |
| Profile management | PASS | `AccountController.Profile/UpdateProfile/ChangePassword` |
| Delivery address CRUD | PASS | `AddressesController`; default-address behavior needs edge-case verification |
| Browse products | PASS | `ProductsController.Index`, `Views/Products/Index.cshtml` |
| Search | PASS | Name/description contains filter |
| Category filter | PASS | `categoryId` filter |
| Price filter | PASS | `minPrice` and `maxPrice` filters |
| Price sort | PASS | Ascending/descending sort |
| Product details | PASS | `ProductsController.Details` |
| Images/prices/availability | PASS | Product image helper, price, stock status |
| Add to cart | PASS | `CartService.AddAsync` |
| Update quantities | PASS | `CartService.UpdateAsync` |
| Remove items | PASS | `CartService.RemoveAsync` |
| Checkout | PASS | `CheckoutController` and checkout view |
| Place orders | PASS | `OrderService.PlaceOrderAsync` |
| Cash on Delivery | PASS | `PaymentMethod.CashOnDelivery` |
| Order history | PASS | `OrdersController.Index` |
| Order details | PASS | `OrdersController.Details` |
| Status tracking | PASS | Customer tracker view |
| Reviews and ratings | PASS | Purchase-gated reviews and one review per user/product |

### Admin module

| Requirement | Status | Evidence/notes |
|---|---|---|
| Admin authentication | PASS | Identity login redirects Admin to dashboard |
| Dashboard | PASS | `AdminController.Index` |
| Product CRUD | PASS | `AdminProductsController`; delete becomes inactive when referenced |
| Product image uploads | PARTIAL | Extension/MIME/size checks exist, but file contents are not validated |
| Category management | PASS | `AdminCategoriesController` |
| Customer management | PASS | Customer list and lock/unlock |
| Order management | PASS | `AdminOrdersController` |
| Status updates | PARTIAL | Sequential intent exists but allowed transitions need stronger server validation |
| Stock management | PASS | `UpdateStock` and order deduction |
| Inventory management | PASS | Stock updates and cancellation restoration |
| Sales reports | PARTIAL | Basic reports exist; category and top-product views include all-time data |
| Order reports | PASS | Status counts and recent orders |
| Role protection | PASS | Admin controllers use `[Authorize(Roles = "Admin")]` |

### Database and order management

| Requirement | Status | Evidence/notes |
|---|---|---|
| Unique order number | PASS | Generated and database unique index |
| Pending/Confirmed/Processing/Shipped/Delivered/Cancelled | PASS | `OrderStatus` enum |
| Automatic totals | PASS | `OrderService.CalculateTotals` |
| Inventory deduction | PASS | Placement loop subtracts stock inside transaction |
| Stock validation | PASS | Cart and placement validation |
| Cancellation restoration | PASS | `ChangeStatusAsync` restores stock |
| Duplicate/invalid prevention | PARTIAL | Cart is cleared after placement and stock is checked, but concurrent duplicate processing needs stronger row-level handling |

### Database entities

| Entity/relationship | Status | Evidence/notes |
|---|---|---|
| ApplicationUser | PASS | `IdentityUser` with profile, addresses, and orders |
| CustomerProfile | PASS | One-profile convention; explicit one-to-one configuration is missing |
| Address | PASS | User one-to-many |
| Product | PASS | Category and reviews relationships |
| Category | PASS | One-to-many products |
| Cart | PASS | Unique user index |
| CartItem | PASS | Unique cart/product index |
| Order | PASS | User and items relationships |
| OrderItem | PASS | Order and product relationships |
| Payment | PASS | One-to-one order/payment |
| Review | PASS | One review per product/user index |
| Required/nullable fields | PARTIAL | Data annotations and conventions cover most fields, but several order/address relationships can be made explicit |
| Decimal precision | PASS | Product/order/payment prices configured as decimal(18,2) |
| Referential integrity | PASS | Restrict behavior used for important references |
| EF migrations | FAIL | No `Migrations` folder exists |

### Security, UI, deployment

| Requirement | Status | Evidence/notes |
|---|---|---|
| Password security | PASS | Identity password hashing and lockout |
| Server-side validation | PASS | Data annotations and controller checks |
| Anti-forgery | PASS | POST mutating actions use validation tokens |
| SQL injection protection | PASS | EF parameterized queries |
| XSS protection | PASS | Razor encodes rendered values |
| Server-calculated prices | PASS | Checkout ignores browser totals |
| Card data storage | PASS | COD only |
| Secure uploads | PARTIAL | Extension/MIME/size checks; magic bytes and extension/size filename validation need strengthening |
| Responsive UI | PARTIAL | Bootstrap and breakpoints exist; visual/browser testing remains |
| Professional homepage/navigation/footer | PASS | Implemented |
| `.gitignore` | PASS | Local/build/secret exclusions present |
| README | PASS | Setup and deployment instructions present |
| Docker | PASS | Dockerfile and compose present |
| GitHub Actions CI | PASS | Restore/build/Docker build workflow |
| GitHub repository readiness | NOT TESTED | Repository state remote/commit history not available in this audit |
| Azure readiness | PARTIAL | Configuration guidance and Docker support exist; deployment not exercised |

## 5. Bugs and implementation issues found

1. `EF Core migrations` are absent; startup only uses `EnsureCreated` when no migration exists.
2. The reports page is labeled 30 days, but category and top-product calculations currently include all order history.
3. Uploaded image MIME/extension checks do not verify actual file content.
4. `CustomerProfile` lacks explicit one-to-one configuration.
5. There is no explicit category-name unique constraint.
6. Address edit can leave a user with no default address if the default address is unchecked.
7. Changing password can lose submitted password field state on validation failure.
8. Order status transitions allow cancellation or progression in a way that should be more strictly validated server-side.
9. The review rule allows review after an order is placed but not yet delivered/cancelled.
10. Docker and compose contain hard-coded development credentials/passwords. They are not secrets in source if treated as examples, but production should replace them.
11. No automated test project exists.
12. Local runtime starts successfully, but SQL Server Express/LocalDB and Visual Studio 2026 behavior are not fully environment-testable.
13. `HomeVm.TopRated` is unused and `HomeController.Index` does not populate it.

## 6. Prioritized issues

### High

- Add and verify EF Core migrations.
- Strengthen status transitions and order concurrency.
- Improve image upload validation.
- Add automated tests for order, inventory, authorization, and checkout behavior.

### Medium

- Fix default address edge case.
- Correct 30-day category/top-product reports.
- Make CustomerProfile and category constraints explicit.
- Improve password-validation view state.
- Replace or document hard-coded Docker credentials.

### Low

- Remove unused `TopRated` property or populate and display it.
- Add responsive/browser automation validation.
- Add Azure deployment verification and stronger production logging.

## 7. Final verification after fixes

### Implemented fixes

- Added the initial EF Core migration and a model-sync migration.
- Added startup migration baselining for databases originally created by `EnsureCreated`, preserving existing data.
- Added explicit CustomerProfile one-to-one configuration.
- Added a unique Category name index.
- Fixed the address edit default-address edge case.
- Preserved password form state after validation failure.
- Restricted order status changes to sequential valid transitions or admin cancellation.
- Strengthened order stock updates against concurrent stock changes.
- Added order-number uniqueness checking.
- Added real image magic-byte validation alongside extension/MIME/size checks.
- Limited category and top-product report calculations to the last 30 days.
- Removed the unused `HomeVm.TopRated` property.

### Verification results

| Check | Result |
|---|---|
| .NET SDK available | PASS – SDK 11 builds `net10.0`; ASP.NET Core runtime 10.0.15 is installed |
| `dotnet restore` | PASS |
| `dotnet build` | PASS – zero warnings, zero errors |
| EF Core migration generation | PASS – InitialCreate and SyncModel migrations generated |
| Existing SQL Server LocalDB startup | PASS – database migration check and app startup succeeded |
| Homepage HTTP route | PASS – HTTP 200 |
| Public product/account routes | PASS – HTTP 200 |
| Anonymous admin access | PASS – redirected to login with `ReturnUrl` |
| Seed admin login | PASS – redirected to `/Admin` |
| Admin dashboard, customers, reports, orders, products, categories | PASS – HTTP 200 |
| Seed customer login | PASS – customer redirects to home |
| Customer orders, addresses, cart, checkout, profile | PASS – HTTP 200 |
| `dotnet test` | NOT TESTED – no test project/automated test cases exist in the solution |
| Browser visual and workflow testing | NOT TESTED – HTTP smoke testing completed; no full browser automation run |

### Updated requirement summary

- Technology stack: PASS
- Customer and admin core workflows: PASS
- Database entities and relationships: PASS
- EF Core migrations: PASS
- Address CRUD edge case: PASS
- 30-day reporting: PASS
- Secure image validation: PASS
- Sequential order status transitions: PASS
- Automated tests: NOT TESTED
- Visual desktop/tablet/mobile browser verification: NOT TESTED
- Visual Studio 2026: NOT TESTED
- GitHub remote/commit readiness: NOT TESTED; the workspace is not a Git repository
- Azure deployment: NOT TESTED; configuration guidance exists and Docker support is present

### Remaining issues

1. Add a dedicated test project covering cart, checkout, inventory, authorization, status transitions, and invalid inputs.
2. Complete visual browser testing at desktop, tablet, and mobile sizes.
3. Run Visual Studio 2026-specific validation on a Visual Studio 2026 workstation.
4. Initialize Git, add the remote, and create meaningful commits if GitHub publishing is required.
5. Replace Docker development passwords and seeded account passwords before production deployment.
6. Exercise Azure App Service/Container deployment with a real Azure SQL or SQL Server connection.

### Running application

The application is currently running at:

- `http://localhost:5080`

Initial admin seeding is now opt-in through `Bootstrap__AdminPassword`; no default password is documented or stored in source.
