using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Cartly_MVC.Models;

// IdentityUser fournit déjà Id, Email, PasswordHash, PhoneNumber...
// On ajoute seulement les informations propres à la boutique.
public class ApplicationUser : IdentityUser
{
    [MaxLength(60)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(60)]
    public string LastName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Cart? Cart { get; set; }
    public ICollection<Address> Addresses { get; set; } = new List<Address>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<ChatConversation> ChatConversations { get; set; } = new List<ChatConversation>();

    public string FullName => $"{FirstName} {LastName}";
}
