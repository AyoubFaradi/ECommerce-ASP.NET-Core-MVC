using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

public class Brand
{
    public int BrandId { get; set; }

    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
