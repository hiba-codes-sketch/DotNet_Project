using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using ShopEase.Models;

namespace ShopEase.ViewModels;

public class DashboardVm
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public Dictionary<OrderStatus, int> StatusCounts { get; set; } = new();
    public List<Order> RecentOrders { get; set; } = new();
    public List<Product> LowStock { get; set; } = new();
}

public class ProductFormVm
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(0.01, 10000000, ErrorMessage = "Price 0.01 se zyada honi chahiye.")]
    public decimal Price { get; set; }

    [Range(0, 100000), Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Display(Name = "Active (customers ko nazar aaye)")]
    public bool IsActive { get; set; } = true;

    public string? ExistingImageUrl { get; set; }

    [Display(Name = "Product image")]
    public IFormFile? ImageFile { get; set; }

    public List<SelectListItem> Categories { get; set; } = new();
}

public class SalesDayVm { public DateTime Date { get; set; } public int Orders { get; set; } public decimal Revenue { get; set; } }
public class NamedTotalVm { public string Name { get; set; } = ""; public int Quantity { get; set; } public decimal Revenue { get; set; } }

public class ReportsVm
{
    public List<SalesDayVm> Last30Days { get; set; } = new();
    public List<NamedTotalVm> ByCategory { get; set; } = new();
    public List<NamedTotalVm> TopProducts { get; set; } = new();
    public decimal Revenue30 { get; set; }
    public int Orders30 { get; set; }
}

public class CustomerRowVm
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public DateTime Joined { get; set; }
    public int Orders { get; set; }
    public decimal Spent { get; set; }
    public bool IsLocked { get; set; }
}
