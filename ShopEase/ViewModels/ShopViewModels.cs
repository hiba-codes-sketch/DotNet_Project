using System.ComponentModel.DataAnnotations;
using ShopEase.Models;

namespace ShopEase.ViewModels;

public class HomeVm
{
    public List<Category> Categories { get; set; } = new();
    public List<Product> Latest { get; set; } = new();
}

public class ProductListVm
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Q { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}

public class ProductDetailsVm
{
    public Product Product { get; set; } = null!;
    public List<Product> Related { get; set; } = new();
    public bool CanReview { get; set; }
    public Review? MyReview { get; set; }
}

public class CheckoutVm
{
    public List<CartItem> Items { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
    public decimal SubTotal { get; set; }
    public decimal Shipping { get; set; }
    public decimal Total { get; set; }

    // 0 ya null = naya address
    public int? SelectedAddressId { get; set; }

    [StringLength(100), Display(Name = "Full name")] public string? FullName { get; set; }
    [StringLength(200), Display(Name = "Street address")] public string? Street { get; set; }
    [StringLength(80)] public string? City { get; set; }
    [Phone, StringLength(20)] public string? Phone { get; set; }
}
