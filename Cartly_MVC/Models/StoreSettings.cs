namespace Cartly_MVC.Models;

// Paramètres de la boutique, lus dans la section "Store" de appsettings.json.
public class StoreSettings
{
    public string Name { get; set; } = "Cartly";

    // La culture détermine le format des dates et des nombres.
    public string Culture { get; set; } = "fr-FR";

    // Symbole affiché après les prix.
    public string Currency { get; set; } = "DH";

    public decimal ShippingCost { get; set; }
    public decimal FreeShippingThreshold { get; set; }
}
