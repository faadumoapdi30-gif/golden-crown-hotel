using System.Text;
using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.Management)]
public class ReportsController : BaseController
{
    private readonly SettingsService _settings;

    public ReportsController(HotelDbContext db, SettingsService settings) : base(db)
    {
        _settings = settings;
    }

    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        var model = await BuildReportAsync(from, to);
        return View(model);
    }

    public async Task<IActionResult> Export(DateOnly? from, DateOnly? to)
    {
        var model = await BuildReportAsync(from, to);

        var payments = await Db.Payments
            .Include(p => p.Reservation!).ThenInclude(r => r.Customer)
            .Where(p => p.Status == PaymentStatus.Paid
                && p.PaidAt >= model.From.ToDateTime(TimeOnly.MinValue)
                && p.PaidAt < model.To.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .OrderBy(p => p.PaidAt)
            .AsNoTracking()
            .ToListAsync();

        var builder = new StringBuilder();
        builder.AppendLine("Payment No,Date,Reservation,Guest,Method,Amount");
        foreach (var payment in payments)
        {
            builder.AppendLine(string.Join(',',
                Quote(payment.PaymentNumber),
                Quote(payment.PaidAt?.ToString("yyyy-MM-dd") ?? ""),
                Quote(payment.Reservation?.Reference),
                Quote(payment.Reservation?.Customer?.FullName),
                Quote(payment.Method.Label()),
                payment.Amount.ToString("0.00")));
        }

        builder.AppendLine();
        builder.AppendLine($"Total,,,{Quote(model.Hotel.Name)},{payments.Count},{model.Revenue:0.00}");

        var bytes = Encoding.UTF8.GetBytes(builder.ToString());
        return File(bytes, "text/csv",
            $"golden-crown-revenue-{model.From:yyyyMMdd}-{model.To:yyyyMMdd}.csv");
    }

    private async Task<ReportsViewModel> BuildReportAsync(DateOnly? from, DateOnly? to)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = from ?? new DateOnly(today.Year, today.Month, 1);
        var end = to ?? today;

        if (end < start)
        {
            (start, end) = (end, start);
        }

        var startDate = start.ToDateTime(TimeOnly.MinValue);
        var endDate = end.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var days = Math.Max(1, end.DayNumber - start.DayNumber + 1);

        var model = new ReportsViewModel
        {
            From = start,
            To = end,
            Hotel = await _settings.GetAsync()
        };

        var paymentsInRange = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid
                && p.PaidAt >= startDate && p.PaidAt < endDate)
            .Select(p => new { p.Amount, p.PaidAt })
            .ToListAsync();

        model.Revenue = paymentsInRange.Sum(p => p.Amount);

        var bookingsInRange = await Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Where(r => r.CreatedAt >= startDate && r.CreatedAt < endDate)
            .AsNoTracking()
            .ToListAsync();

        model.Bookings = bookingsInRange.Count;
        model.CancelledBookings = bookingsInRange.Count(r => r.Status == ReservationStatus.Cancelled);
        model.AverageStay = bookingsInRange.Count == 0
            ? 0
            : Math.Round((decimal)bookingsInRange.Average(r => r.Nights), 1);

        // Room nights for stays overlapping the range.
        var overlapping = await Db.Reservations
            .Where(r => r.Status != ReservationStatus.Cancelled
                && r.Status != ReservationStatus.NoShow
                && r.CheckInDate < end.AddDays(1)
                && r.CheckOutDate > start)
            .Select(r => new
            {
                r.CheckInDate,
                r.CheckOutDate,
                r.TotalAmount,
                r.Status,
                RoomType = r.Room!.RoomType!.Name
            })
            .ToListAsync();

        foreach (var reservation in overlapping)
        {
            var overlapStart = reservation.CheckInDate > start ? reservation.CheckInDate : start;
            var overlapEnd = reservation.CheckOutDate < end.AddDays(1)
                ? reservation.CheckOutDate
                : end.AddDays(1);
            model.RoomNights += Math.Max(0, overlapEnd.DayNumber - overlapStart.DayNumber);
        }

        var totalRooms = await Db.Rooms.CountAsync(r => r.IsActive);
        model.AvailableRoomNights = totalRooms * days;
        model.Occupancy = model.AvailableRoomNights == 0
            ? 0
            : Math.Round(model.RoomNights * 100.0 / model.AvailableRoomNights, 1);
        model.Adr = model.RoomNights == 0 ? 0 : Math.Round(model.Revenue / model.RoomNights, 2);
        model.RevPar = model.AvailableRoomNights == 0
            ? 0
            : Math.Round(model.Revenue / model.AvailableRoomNights, 2);

        model.PaymentsByMethod = (await Db.Payments
                .Where(p => p.Status == PaymentStatus.Paid
                    && p.PaidAt >= startDate && p.PaidAt < endDate)
                .GroupBy(p => p.Method)
                .Select(g => new { Method = g.Key, Count = g.Count(), Total = g.Sum(p => p.Amount) })
                .ToListAsync())
            .Select(x => new PaymentMethodBreakdown(x.Method.Label(), x.Count, x.Total))
            .OrderByDescending(x => x.Total)
            .ToList();

        var roomNightsByType = overlapping
            .GroupBy(r => r.RoomType ?? "Unassigned")
            .ToDictionary(
                g => g.Key,
                g => g.Sum(r =>
                {
                    var overlapStart = r.CheckInDate > start ? r.CheckInDate : start;
                    var overlapEnd = r.CheckOutDate < end.AddDays(1) ? r.CheckOutDate : end.AddDays(1);
                    return Math.Max(0, overlapEnd.DayNumber - overlapStart.DayNumber);
                }));

        var revenueByType = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid
                && p.PaidAt >= startDate && p.PaidAt < endDate)
            .GroupBy(p => p.Reservation!.Room!.RoomType!.Name)
            .Select(g => new
            {
                RoomType = g.Key,
                Revenue = g.Sum(p => p.Amount),
                Bookings = g.Select(p => p.ReservationId).Distinct().Count()
            })
            .OrderByDescending(x => x.Revenue)
            .ToListAsync();

        model.RevenueByRoomType = revenueByType
            .Select(x => new RoomTypeRevenue(
                x.RoomType ?? "Unassigned",
                x.Bookings,
                roomNightsByType.GetValueOrDefault(x.RoomType ?? "Unassigned"),
                x.Revenue))
            .ToList();

        var topCustomers = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid
                && p.PaidAt >= startDate && p.PaidAt < endDate
                && p.Reservation != null && p.Reservation.Customer != null)
            .GroupBy(p => new
            {
                p.Reservation!.Customer!.FirstName,
                p.Reservation.Customer.LastName,
                p.Reservation.Customer.Email
            })
            .Select(g => new
            {
                g.Key.FirstName,
                g.Key.LastName,
                g.Key.Email,
                Stays = g.Select(p => p.ReservationId).Distinct().Count(),
                Total = g.Sum(p => p.Amount)
            })
            .OrderByDescending(x => x.Total)
            .Take(6)
            .ToListAsync();

        model.TopCustomers = topCustomers
            .Select(x => new CustomerSpend(
                $"{x.FirstName} {x.LastName}", x.Email, x.Stays, x.Total))
            .ToList();

        // Chart: daily when the range is short, monthly otherwise.
        if (days <= 45)
        {
            model.DailyRevenue = Enumerable.Range(0, days)
                .Select(offset =>
                {
                    var day = start.AddDays(offset);
                    var total = paymentsInRange
                        .Where(p => p.PaidAt!.Value.Date == day.ToDateTime(TimeOnly.MinValue).Date)
                        .Sum(p => p.Amount);
                    return new ChartPoint(day.ToString("dd"), total, day.ToString("dd MMM"));
                })
                .ToList();
        }
        else
        {
            var months = new List<ChartPoint>();
            var cursor = new DateOnly(start.Year, start.Month, 1);
            while (cursor <= end)
            {
                var monthTotal = paymentsInRange
                    .Where(p => p.PaidAt!.Value.Year == cursor.Year && p.PaidAt.Value.Month == cursor.Month)
                    .Sum(p => p.Amount);
                months.Add(new ChartPoint(cursor.ToString("MMM"), monthTotal, cursor.ToString("MMM yyyy")));
                cursor = cursor.AddMonths(1);
            }

            model.DailyRevenue = months;
        }

        model.RecentBookings = await Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Where(r => r.CreatedAt >= startDate && r.CreatedAt < endDate)
            .OrderByDescending(r => r.CreatedAt)
            .Take(8)
            .AsNoTracking()
            .ToListAsync();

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

        model.Outstanding = activeReservations.Sum(r =>
            Math.Max(0, r.TotalAmount - paidByReservation.GetValueOrDefault(r.Id)));

        return model;
    }

    private static string Quote(string? value) =>
        $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}
