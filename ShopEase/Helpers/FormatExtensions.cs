using ShopEase.Models;

namespace ShopEase.Helpers;

public static class FormatExtensions
{
    public static string Pkr(this decimal v) => "Rs. " + v.ToString("#,##0.##");

    public static string ToBadgeClass(this OrderStatus s) => s switch
    {
        OrderStatus.Pending => "text-bg-warning",
        OrderStatus.Confirmed => "text-bg-info",
        OrderStatus.Processing => "text-bg-primary",
        OrderStatus.Shipped => "text-bg-secondary",
        OrderStatus.Delivered => "text-bg-success",
        OrderStatus.Cancelled => "text-bg-danger",
        _ => "text-bg-light"
    };

    public static string ImageOrDefault(this Product p) =>
        string.IsNullOrWhiteSpace(p.ImageUrl) ? "/images/placeholder.svg" : p.ImageUrl!;
}
