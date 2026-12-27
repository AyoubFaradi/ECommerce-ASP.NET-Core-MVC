namespace ECommerce_MVC.Models;

// Paramètres de la boutique, lus dans la section "Store" de appsettings.json.
public class StoreSettings
{
    public string Name { get; set; } = "Kalyo";

    // La culture détermine la devise : fr-FR = €, fr-MA = DH, fr-CA = $.
    public string Culture { get; set; } = "fr-FR";

    public decimal ShippingCost { get; set; }
    public decimal FreeShippingThreshold { get; set; }
}
