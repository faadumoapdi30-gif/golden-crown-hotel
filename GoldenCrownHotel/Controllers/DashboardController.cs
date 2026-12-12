using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class DashboardController : BaseController
{
    private readonly SettingsService _settings;

    public DashboardController(HotelDbContext db, SettingsService settings) : base(db)
    {
        _settings = settings;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var nextMonth = monthStart.AddMonths(1);
        var lastMonthStart = monthStart.AddMonths(-1);

        var model = new DashboardViewModel
        {
            Hotel = await _settings.GetAsync()
        };

        var statusCounts = await Db.Rooms
            .Where(r => r.IsActive)
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        model.TotalRooms = statusCounts.Sum(c => c.Count);
        model.AvailableRooms = statusCounts.FirstOrDefault(c => c.Status == RoomStatus.Available)?.Count ?? 0;
        model.OccupiedRooms = statusCounts.FirstOrDefault(c => c.Status == RoomStatus.Occupied)?.Count ?? 0;
        model.CleaningRooms = statusCounts.FirstOrDefault(c => c.Status == RoomStatus.Cleaning)?.Count ?? 0;
        model.MaintenanceRooms = statusCounts.FirstOrDefault(c => c.Status == RoomStatus.Maintenance)?.Count ?? 0;
        model.OutOfServiceRooms = statusCounts.FirstOrDefault(c => c.Status == RoomStatus.OutOfService)?.Count ?? 0;

        model.OccupancyRate = model.TotalRooms == 0
            ? 0
            : Math.Round(model.OccupiedRooms * 100.0 / model.TotalRooms, 1);

        model.InHouseGuests = await Db.Reservations.CountAsync(r => r.Status == ReservationStatus.CheckedIn);

        model.ArrivalsToday = await Db.Reservations.CountAsync(r =>
            r.CheckInDate == today
            && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending));

        model.DeparturesToday = await Db.Reservations.CountAsync(r =>
            r.CheckOutDate <= today && r.Status == ReservationStatus.CheckedIn);

        model.BookingsThisMonth = await Db.Reservations.CountAsync(r =>
            r.CreatedAt >= monthStart && r.CreatedAt < nextMonth);

        model.RevenueThisMonth = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= monthStart && p.PaidAt < nextMonth)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;

        model.RevenueLastMonth = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= lastMonthStart && p.PaidAt < monthStart)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;

        // Outstanding balance across all active reservations.
        var activeReservations = await Db.Reservations
            .Where(r => r.Status == ReservationStatus.Pending
                || r.Status == ReservationStatus.Confirmed
                || r.Status == ReservationStatus.CheckedIn)
            .Select(r => new { r.Id, r.TotalAmount })
            .ToListAsync();

        var activeIds = activeReservations.Select(r => r.Id).ToList();
        var paidByReservation = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid && activeIds.Contains(p.ReservationId))
            .GroupBy(p => p.ReservationId)
            .Select(g => new { ReservationId = g.Key, Total = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(x => x.ReservationId, x => x.Total);

        model.OutstandingBalance = activeReservations.Sum(r =>
            Math.Max(0, r.TotalAmount - paidByReservation.GetValueOrDefault(r.Id)));

        model.Arrivals = await Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Where(r => r.CheckInDate <= today
                && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending))
            .OrderBy(r => r.CheckInDate)
            .Take(6)
            .AsNoTracking()
            .ToListAsync();

        model.Departures = await Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Where(r => r.CheckOutDate <= today && r.Status == ReservationStatus.CheckedIn)
            .OrderBy(r => r.CheckOutDate)
            .Take(6)
            .AsNoTracking()
            .ToListAsync();

        model.RecentReservations = await Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .OrderByDescending(r => r.CreatedAt)
            .Take(6)
            .AsNoTracking()
            .ToListAsync();

        model.OpenTasks = await Db.HousekeepingTasks
            .Include(t => t.Room)
            .Where(t => t.Status == HousekeepingStatus.Pending || t.Status == HousekeepingStatus.InProgress)
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.ScheduledFor)
            .Take(5)
            .AsNoTracking()
            .ToListAsync();

        var trendStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var trendPayments = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt != null && p.PaidAt >= trendStart)
            .Select(p => new { p.Amount, p.PaidAt })
            .ToListAsync();

        model.RevenueTrend = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var month = trendStart.AddMonths(offset);
                var total = trendPayments
                    .Where(p => p.PaidAt!.Value.Year == month.Year && p.PaidAt.Value.Month == month.Month)
                    .Sum(p => p.Amount);
                return new ChartPoint(month.ToString("MMM"), total, month.ToString("MMM yyyy"));
            })
            .ToList();

        model.RoomTypes = await Db.RoomTypes
            .Where(t => t.IsActive)
            .Select(t => new RoomTypeOccupancy(
                t.Name,
                t.Rooms.Count(r => r.IsActive),
                t.Rooms.Count(r => r.IsActive && r.Status == RoomStatus.Occupied),
                Db.Payments
                    .Where(p => p.Status == PaymentStatus.Paid
                        && p.PaidAt >= monthStart && p.PaidAt < nextMonth
                        && p.Reservation!.Room!.RoomTypeId == t.Id)
                    .Sum(p => (decimal?)p.Amount) ?? 0m))
            .ToListAsync();

        return View(model);
    }
}
