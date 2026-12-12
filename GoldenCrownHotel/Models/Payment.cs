using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoldenCrownHotel.Models;

public class Payment
{
    public int Id { get; set; }

    [Required, StringLength(24)]
    [Display(Name = "Payment no.")]
    public string PaymentNumber { get; set; } = string.Empty;

    [Display(Name = "Reservation")]
    public int ReservationId { get; set; }

    public Reservation? Reservation { get; set; }

    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    public PaymentStatus Status { get; set; } = PaymentStatus.Paid;

    [StringLength(120)]
    [Display(Name = "Transaction reference")]
    public string? TransactionReference { get; set; }

    [Display(Name = "Paid at")]
    public DateTime? PaidAt { get; set; } = DateTime.UtcNow;

    [StringLength(500)]
    public string? Notes { get; set; }

    [StringLength(150)]
    [Display(Name = "Received by")]
    public string? ReceivedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string StatusLabel => Status switch
    {
        PaymentStatus.Paid => "Paid",
        PaymentStatus.Pending => "Pending",
        PaymentStatus.Refunded => "Refunded",
        PaymentStatus.Failed => "Failed",
        _ => Status.ToString()
    };
}
