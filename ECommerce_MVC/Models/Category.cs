using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

public class Category
{
    public int CategoryId { get; set; }

    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
