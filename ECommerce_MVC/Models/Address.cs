using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

public class Address
{
    public int AddressId { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [MaxLength(200)]
    public string Street { get; set; } = string.Empty;

    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(15)]
    public string PostalCode { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Country { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public string FullAddress => $"{Street}, {PostalCode} {City}, {Country}";
}
