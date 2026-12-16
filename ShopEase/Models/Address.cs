using System.ComponentModel.DataAnnotations;
namespace ShopEase.Models;

public class Address
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = string.Empty;
    [Required, StringLength(200), Display(Name = "Street address")] public string Street { get; set; } = string.Empty;
    [Required, StringLength(80)] public string City { get; set; } = string.Empty;
    [StringLength(80)] public string? Province { get; set; }
    [StringLength(10), Display(Name = "Postal code")] public string? PostalCode { get; set; }
    [Required, Phone, StringLength(20)] public string Phone { get; set; } = string.Empty;
    [Display(Name = "Make this my default address")] public bool IsDefault { get; set; }
}
