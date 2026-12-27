using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace ECommerce_MVC.Extensions;

public static class EnumExtensions
{
    // Retourne le texte français de l'attribut [Display], ex. : OrderStatus.Pending => « En attente ».
    public static string GetDisplayName(this Enum value)
    {
        FieldInfo? field = value.GetType().GetField(value.ToString());
        return field?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
    }
}
