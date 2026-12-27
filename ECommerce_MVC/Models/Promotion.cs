using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.Models;

public class Promotion
{
    public int PromotionId { get; set; }

    [MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public bool IsActive { get; set; } = true;

    // La date de fin est incluse dans la période de validité.
    public bool IsValidNow =>
        IsActive && StartDate.Date <= DateTime.Today && EndDate.Date >= DateTime.Today;
}
