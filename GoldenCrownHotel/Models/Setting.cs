using System.ComponentModel.DataAnnotations;

namespace GoldenCrownHotel.Models;

public class Setting
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Key { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Value { get; set; }

    [StringLength(60)]
    public string Group { get; set; } = "General";
}

public sealed record HotelSettings(
    string Name,
    string Tagline,
    string Address,
    string Phone,
    string Email,
    string Website,
    string CurrencySymbol,
    decimal TaxRate,
    string CheckInTime,
    string CheckOutTime)
{
    public static HotelSettings Default => new(
        "Golden Crown Hotel",
        "Timeless comfort in the heart of the city",
        "12 Crown Avenue, City Center",
        "+1 (555) 010-2040",
        "reservations@goldencrownhotel.com",
        "www.goldencrownhotel.com",
        "$",
        10m,
        "14:00",
        "11:00");

    public decimal TaxMultiplier => 1 + (TaxRate / 100m);
}
