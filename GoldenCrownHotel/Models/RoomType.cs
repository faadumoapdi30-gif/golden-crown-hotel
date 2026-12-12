using System.ComponentModel.DataAnnotations;

namespace GoldenCrownHotel.Models;

public class RoomType
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Room type")]
    public string Name { get; set; } = string.Empty;

    [StringLength(600)]
    public string? Description { get; set; }

    [Range(0, 1000000)]
    [Display(Name = "Nightly rate")]
    public decimal BasePrice { get; set; }

    [Range(1, 20)]
    public int Capacity { get; set; } = 2;

    [StringLength(80)]
    [Display(Name = "Bed type")]
    public string BedType { get; set; } = "King bed";

    [Range(0, 1000)]
    [Display(Name = "Size (m²)")]
    public int SizeSqm { get; set; }

    [StringLength(400)]
    [Display(Name = "Amenities")]
    public string? Amenities { get; set; }

    [StringLength(500)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Room> Rooms { get; set; } = new List<Room>();

    public string[] AmenityList =>
        string.IsNullOrWhiteSpace(Amenities)
            ? []
            : Amenities.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
