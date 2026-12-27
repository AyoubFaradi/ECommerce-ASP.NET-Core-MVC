using System.ComponentModel.DataAnnotations;

namespace ECommerce_MVC.ViewModels;

public class RegisterViewModel
{
    [Display(Name = "Prénom")]
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(60, ErrorMessage = "Le prénom ne peut pas dépasser {1} caractères.")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(60, ErrorMessage = "Le nom ne peut pas dépasser {1} caractères.")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Adresse e-mail")]
    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [StringLength(150, ErrorMessage = "L'adresse e-mail est trop longue.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Mot de passe")]
    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Confirmer le mot de passe")]
    [Required(ErrorMessage = "Confirmez le mot de passe.")]
    [Compare(nameof(Password), ErrorMessage = "Les deux mots de passe sont différents.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Display(Name = "Adresse e-mail")]
    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Mot de passe")]
    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Rester connecté")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ProfileViewModel
{
    [Display(Name = "Prénom")]
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(60, ErrorMessage = "Le prénom ne peut pas dépasser {1} caractères.")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(60, ErrorMessage = "Le nom ne peut pas dépasser {1} caractères.")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Téléphone")]
    [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
    [StringLength(30, ErrorMessage = "Le numéro de téléphone est trop long.")]
    public string? PhoneNumber { get; set; }
}

public class ChangePasswordViewModel
{
    [Display(Name = "Mot de passe actuel")]
    [Required(ErrorMessage = "Saisissez votre mot de passe actuel.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Display(Name = "Nouveau mot de passe")]
    [Required(ErrorMessage = "Saisissez un nouveau mot de passe.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "Confirmer le nouveau mot de passe")]
    [Required(ErrorMessage = "Confirmez le nouveau mot de passe.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Les deux mots de passe sont différents.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class AddressViewModel
{
    public int AddressId { get; set; }

    [Display(Name = "Rue et numéro")]
    [Required(ErrorMessage = "La rue est obligatoire.")]
    [StringLength(200, ErrorMessage = "La rue ne peut pas dépasser {1} caractères.")]
    public string Street { get; set; } = string.Empty;

    [Display(Name = "Ville")]
    [Required(ErrorMessage = "La ville est obligatoire.")]
    [StringLength(100, ErrorMessage = "La ville ne peut pas dépasser {1} caractères.")]
    public string City { get; set; } = string.Empty;

    [Display(Name = "Code postal")]
    [Required(ErrorMessage = "Le code postal est obligatoire.")]
    [StringLength(15, ErrorMessage = "Le code postal ne peut pas dépasser {1} caractères.")]
    public string PostalCode { get; set; } = string.Empty;

    [Display(Name = "Pays")]
    [Required(ErrorMessage = "Le pays est obligatoire.")]
    [StringLength(80, ErrorMessage = "Le pays ne peut pas dépasser {1} caractères.")]
    public string Country { get; set; } = string.Empty;

    [Display(Name = "Utiliser comme adresse par défaut")]
    public bool IsDefault { get; set; }

    // Page vers laquelle revenir après l'enregistrement (ex. : la validation de commande).
    public string? ReturnUrl { get; set; }
}
