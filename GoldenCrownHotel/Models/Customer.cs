using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoldenCrownHotel.Models;

public class Customer
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(150), EmailAddress]
    public string? Email { get; set; }

    [Required, StringLength(30)]
    [Phone]
    public string Phone { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Nationality { get; set; }

    [StringLength(60)]
    [Display(Name = "ID / passport")]
    public string? IdNumber { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(60)]
    public string? City { get; set; }

    [StringLength(60)]
    public string? Country { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();

    [NotMapped]
    public string Initials => string.Concat(
        (FirstName.Length > 0 ? FirstName[..1] : "?").ToUpperInvariant(),
        (LastName.Length > 0 ? LastName[..1] : "").ToUpperInvariant());
}
