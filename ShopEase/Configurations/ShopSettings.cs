namespace ShopEase.Configurations;

/// appsettings.json ke "Shop" section se bharti hai
public class ShopSettings
{
    public decimal ShippingFee { get; set; } = 200;
    public decimal FreeShippingThreshold { get; set; } = 5000;
}
