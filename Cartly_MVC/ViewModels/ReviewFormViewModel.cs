using System.ComponentModel.DataAnnotations;

namespace Cartly_MVC.ViewModels;

public class ReviewFormViewModel
{
    public int ProductId { get; set; }

    [Display(Name = "Note")]
    [Required(ErrorMessage = "Choisissez une note entre 1 et 5.")]
    [Range(1, 5, ErrorMessage = "Choisissez une note entre 1 et 5.")]
    public int Rating { get; set; }

    [Display(Name = "Commentaire")]
    [StringLength(1000, ErrorMessage = "Le commentaire ne peut pas dépasser {1} caractères.")]
    public string? Comment { get; set; }
}
