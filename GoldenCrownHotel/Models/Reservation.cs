using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoldenCrownHotel.Models;

public class Reservation
{
    public int Id { get; set; }

    [Required, StringLength(24)]
    public string Reference { get; set; } = string.Empty;

    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    public Customer? Customer { get; set; }

    [Display(Name = "Room")]
    public int RoomId { get; set; }

    public Room? Room { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Check-in")]
    public DateOnly CheckInDate { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Check-out")]
    public DateOnly CheckOutDate { get; set; }

    [Range(1, 20)]
    public int Adults { get; set; } = 1;

    [Range(0, 10)]
    public int Children { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    [Column(TypeName = "decimal(12,2)")]
    [Display(Name = "Room rate")]
    public decimal RoomRate { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    [Display(Name = "Tax")]
    public decimal TaxAmount { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    [Display(Name = "Total")]
    public decimal TotalAmount { get; set; }

    [StringLength(600)]
    public string? Notes { get; set; }

    [StringLength(150)]
    [Display(Name = "Created by")]
    public string? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Actual check-in")]
    public DateTime? ActualCheckIn { get; set; }

    [Display(Name = "Actual check-out")]
    public DateTime? ActualCheckOut { get; set; }

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [NotMapped]
    public int Nights => Math.Max(1, CheckOutDate.DayNumber - CheckInDate.DayNumber);

    [NotMapped]
    public decimal AmountPaid => Payments
        .Where(p => p.Status == PaymentStatus.Paid)
        .Sum(p => p.Amount);

    [NotMapped]
    public decimal Balance => Math.Max(0, TotalAmount - AmountPaid + Payments
        .Where(p => p.Status == PaymentStatus.Refunded)
        .Sum(p => p.Amount));
}
