using System.ComponentModel.DataAnnotations;

namespace GoldenCrownHotel.Models;

public class Room
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Room number")]
    public string RoomNumber { get; set; } = string.Empty;

    [Range(0, 200)]
    public int Floor { get; set; } = 1;

    [Display(Name = "Room type")]
    public int RoomTypeId { get; set; }

    public RoomType? RoomType { get; set; }

    public RoomStatus Status { get; set; } = RoomStatus.Available;

    [StringLength(400)]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
