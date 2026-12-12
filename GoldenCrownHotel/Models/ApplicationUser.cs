using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace GoldenCrownHotel.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(120)]
    public string? JobTitle { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length switch
            {
                0 => "U",
                1 => parts[0][..1].ToUpperInvariant(),
                _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant()
            };
        }
    }
}

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Receptionist = "Receptionist";
    public const string Housekeeper = "Housekeeper";

    public const string Staff = Admin + "," + Manager + "," + Receptionist + "," + Housekeeper;
    public const string FrontOffice = Admin + "," + Manager + "," + Receptionist;
    public const string Management = Admin + "," + Manager;

    public static readonly string[] All = [Admin, Manager, Receptionist, Housekeeper];
}
