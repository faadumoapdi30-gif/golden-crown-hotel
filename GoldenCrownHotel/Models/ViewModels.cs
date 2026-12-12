using System.ComponentModel.DataAnnotations;

namespace GoldenCrownHotel.Models;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword))]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class DashboardViewModel
{
    public HotelSettings Hotel { get; set; } = HotelSettings.Default;
    public int TotalRooms { get; set; }
    public int AvailableRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public int CleaningRooms { get; set; }
    public int MaintenanceRooms { get; set; }
    public int OutOfServiceRooms { get; set; }
    public int ArrivalsToday { get; set; }
    public int DeparturesToday { get; set; }
    public int InHouseGuests { get; set; }
    public int BookingsThisMonth { get; set; }
    public decimal RevenueThisMonth { get; set; }
    public decimal RevenueLastMonth { get; set; }
    public decimal OutstandingBalance { get; set; }
    public double OccupancyRate { get; set; }
    public List<Reservation> Arrivals { get; set; } = [];
    public List<Reservation> Departures { get; set; } = [];
    public List<Reservation> RecentReservations { get; set; } = [];
    public List<HousekeepingTask> OpenTasks { get; set; } = [];
    public List<ChartPoint> RevenueTrend { get; set; } = [];
    public List<RoomTypeOccupancy> RoomTypes { get; set; } = [];

    public decimal RevenueChangePercent =>
        RevenueLastMonth <= 0
            ? (RevenueThisMonth > 0 ? 100 : 0)
            : Math.Round((RevenueThisMonth - RevenueLastMonth) / RevenueLastMonth * 100m, 1);
}

public record ChartPoint(string Label, decimal Value, string? SubLabel = null);

public record RoomTypeOccupancy(string Name, int Rooms, int Occupied, decimal Revenue)
{
    public int Percent => Rooms == 0 ? 0 : (int)Math.Round(Occupied * 100.0 / Rooms);
}

public class ReservationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Select a customer.")]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [Required(ErrorMessage = "Select a room.")]
    [Display(Name = "Room")]
    public int RoomId { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Check-in date")]
    public DateOnly CheckInDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required, DataType(DataType.Date)]
    [Display(Name = "Check-out date")]
    public DateOnly CheckOutDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Range(1, 20)]
    public int Adults { get; set; } = 1;

    [Range(0, 10)]
    public int Children { get; set; }

    [Display(Name = "Status")]
    public ReservationStatus Status { get; set; } = ReservationStatus.Confirmed;

    [StringLength(600)]
    public string? Notes { get; set; }

    public decimal RoomRate { get; set; }
    public decimal TaxRate { get; set; }
    public List<Customer> Customers { get; set; } = [];
    public List<RoomOption> Rooms { get; set; } = [];

    public int Nights => Math.Max(1, CheckOutDate.DayNumber - CheckInDate.DayNumber);
    public decimal Subtotal => RoomRate * Nights;
    public decimal Tax => Math.Round(Subtotal * TaxRate / 100m, 2);
    public decimal Total => Subtotal + Tax;
}

public class RoomOption
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public int Capacity { get; set; }
    public string Label => $"{RoomNumber} · {TypeName} · {Rate:N2}/night";
}

public class CustomerDetailsViewModel
{
    public Customer Customer { get; set; } = new();
    public List<Reservation> Reservations { get; set; } = [];
    public decimal TotalSpent { get; set; }
    public decimal Outstanding { get; set; }
    public int Stays { get; set; }
}

public class PaymentFormViewModel
{
    [Required(ErrorMessage = "Choose a reservation.")]
    [Display(Name = "Reservation")]
    public int ReservationId { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Enter an amount greater than zero.")]
    public decimal Amount { get; set; }

    [Display(Name = "Payment method")]
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    public PaymentStatus Status { get; set; } = PaymentStatus.Paid;

    [StringLength(120)]
    [Display(Name = "Transaction reference")]
    public string? TransactionReference { get; set; }

    [Display(Name = "Paid at")]
    public DateTime? PaidAt { get; set; } = DateTime.Now;

    [StringLength(500)]
    public string? Notes { get; set; }

    public List<Reservation> OpenReservations { get; set; } = [];
}

public class InvoiceViewModel
{
    public Reservation Reservation { get; set; } = new();
    public HotelSettings Hotel { get; set; } = HotelSettings.Default;
    public List<Payment> Payments { get; set; } = [];
    public decimal Paid => Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount);
    public decimal Balance => Math.Max(0, Reservation.TotalAmount - Paid);
    public string InvoiceNumber => $"INV-{Reservation.Reference}";
}

public class ReportsViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public HotelSettings Hotel { get; set; } = HotelSettings.Default;
    public decimal Revenue { get; set; }
    public decimal Collected => Revenue;
    public decimal Outstanding { get; set; }
    public decimal Adr { get; set; }
    public decimal RevPar { get; set; }
    public int Bookings { get; set; }
    public int CancelledBookings { get; set; }
    public int RoomNights { get; set; }
    public int AvailableRoomNights { get; set; }
    public double Occupancy { get; set; }
    public decimal AverageStay { get; set; }
    public List<PaymentMethodBreakdown> PaymentsByMethod { get; set; } = [];
    public List<RoomTypeRevenue> RevenueByRoomType { get; set; } = [];
    public List<CustomerSpend> TopCustomers { get; set; } = [];
    public List<ChartPoint> DailyRevenue { get; set; } = [];
    public List<Reservation> RecentBookings { get; set; } = [];
}

public record PaymentMethodBreakdown(string Method, int Count, decimal Total);

public record RoomTypeRevenue(string RoomType, int Bookings, int RoomNights, decimal Revenue);

public record CustomerSpend(string Name, string? Email, int Stays, decimal Total);

public class SettingsViewModel
{
    [Required, StringLength(120)]
    [Display(Name = "Hotel name")]
    public string HotelName { get; set; } = string.Empty;

    [StringLength(160)]
    public string Tagline { get; set; } = string.Empty;

    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [StringLength(120)]
    public string Website { get; set; } = string.Empty;

    [Required, StringLength(6)]
    [Display(Name = "Currency symbol")]
    public string CurrencySymbol { get; set; } = "$";

    [Range(0, 50)]
    [Display(Name = "Tax rate (%)")]
    public decimal TaxRate { get; set; }

    [Required, StringLength(10)]
    [Display(Name = "Check-in time")]
    public string CheckInTime { get; set; } = "14:00";

    [Required, StringLength(10)]
    [Display(Name = "Check-out time")]
    public string CheckOutTime { get; set; } = "11:00";

    public static SettingsViewModel From(HotelSettings s) => new()
    {
        HotelName = s.Name,
        Tagline = s.Tagline,
        Address = s.Address,
        Phone = s.Phone,
        Email = s.Email,
        Website = s.Website,
        CurrencySymbol = s.CurrencySymbol,
        TaxRate = s.TaxRate,
        CheckInTime = s.CheckInTime,
        CheckOutTime = s.CheckOutTime
    };
}

public class UserCreateViewModel
{
    [Required, StringLength(120)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Job title")]
    public string? JobTitle { get; set; }

    [Required]
    public string Role { get; set; } = AppRoles.Receptionist;

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = string.Empty;

    public List<string> Roles { get; set; } = [];
}

public class UserEditViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required, StringLength(120)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Job title")]
    public string? JobTitle { get; set; }

    [Required]
    public string Role { get; set; } = AppRoles.Receptionist;

    [Display(Name = "Active account")]
    public bool IsActive { get; set; } = true;

    public List<string> Roles { get; set; } = [];
}

public class ResetPasswordViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword))]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UserListItem
{
    public ApplicationUser User { get; set; } = new();
    public IList<string> Roles { get; set; } = [];
    public string Role => Roles.FirstOrDefault() ?? "No role";
}

public class FrontDeskViewModel
{    public List<Reservation> Arrivals { get; set; } = [];
    public List<Reservation> InHouse { get; set; } = [];
    public List<Reservation> Departures { get; set; } = [];
    public int ExpectedToday { get; set; }
    public int CheckedInToday { get; set; }
    public int DueOutToday { get; set; }
    public int CheckedOutToday { get; set; }
}

public class HousekeepingBoardViewModel
{
    public List<HousekeepingTask> Tasks { get; set; } = [];
    public List<Room> Rooms { get; set; } = [];
    public int Pending { get; set; }
    public int InProgress { get; set; }
    public int CompletedToday { get; set; }
    public int Overdue { get; set; }
    public List<string> Staff { get; set; } = [];
}
