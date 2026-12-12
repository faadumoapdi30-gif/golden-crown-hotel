using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.FrontOffice)]
public class PaymentsController : BaseController
{
    private const int PageSize = 12;
    private readonly SettingsService _settings;

    public PaymentsController(HotelDbContext db, SettingsService settings) : base(db)
    {
        _settings = settings;
    }

    public async Task<IActionResult> Index(
        string? q, PaymentMethod? method, PaymentStatus? status,
        DateOnly? from, DateOnly? to, int page = 1)
    {
        page = Math.Max(1, page);

        var query = Db.Payments
            .Include(p => p.Reservation!).ThenInclude(r => r.Customer)
            .Include(p => p.Reservation!).ThenInclude(r => r.Room)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.PaymentNumber.Contains(term)
                || (p.Reservation != null && p.Reservation.Reference.Contains(term))
                || (p.Reservation != null && p.Reservation.Customer != null
                    && (p.Reservation.Customer.FirstName.Contains(term)
                        || p.Reservation.Customer.LastName.Contains(term))));
        }

        if (method.HasValue)
        {
            query = query.Where(p => p.Method == method);
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status);
        }

        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(p => p.PaidAt >= start);
        }

        if (to.HasValue)
        {
            var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(p => p.PaidAt < end);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Query = q;
        ViewBag.Method = method;
        ViewBag.Status = status;
        ViewBag.From = from;
        ViewBag.To = to;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        ViewBag.Total = total;
        ViewBag.Methods = Enum.GetValues<PaymentMethod>();
        ViewBag.Statuses = Enum.GetValues<PaymentStatus>();
        ViewBag.Collected = await query.Where(p => p.Status == PaymentStatus.Paid)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? reservationId)
    {
        var model = new PaymentFormViewModel
        {
            OpenReservations = await GetOpenReservationsAsync()
        };

        if (reservationId.HasValue)
        {
            var reservation = model.OpenReservations.FirstOrDefault(r => r.Id == reservationId.Value);
            if (reservation is not null)
            {
                model.ReservationId = reservation.Id;
                model.Amount = reservation.Balance;
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PaymentFormViewModel model)
    {
        var reservation = await Db.Reservations
            .Include(r => r.Payments)
            .Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == model.ReservationId);

        if (reservation is null)
        {
            ModelState.AddModelError(nameof(model.ReservationId), "Choose a valid reservation.");
        }
        else if (model.Amount > reservation.Balance + 0.009m)
        {
            ModelState.AddModelError(nameof(model.Amount),
                $"The amount exceeds the outstanding balance of {reservation.Balance.ToMoney()}.");
        }

        if (!ModelState.IsValid)
        {
            model.OpenReservations = await GetOpenReservationsAsync();
            return View(model);
        }

        var payment = new Payment
        {
            PaymentNumber = await NextPaymentNumberAsync(),
            ReservationId = reservation!.Id,
            Amount = model.Amount,
            Method = model.Method,
            Status = model.Status,
            TransactionReference = model.TransactionReference?.Trim(),
            PaidAt = model.Status == PaymentStatus.Paid
                ? (model.PaidAt ?? DateTime.UtcNow)
                : null,
            Notes = model.Notes?.Trim(),
            ReceivedBy = CurrentUserName,
            CreatedAt = DateTime.UtcNow
        };

        Db.Payments.Add(payment);
        await Db.SaveChangesAsync();

        Success($"{payment.PaymentNumber} recorded for {reservation.Reference}.");
        return RedirectToAction(nameof(Invoice), new { id = reservation.Id });
    }

    public async Task<IActionResult> Invoice(int id)
    {
        var reservation = await Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
        {
            return NotFound();
        }

        var model = new InvoiceViewModel
        {
            Reservation = reservation,
            Hotel = await _settings.GetAsync(),
            Payments = reservation.Payments
                .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
                .ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkPaid(int id)
    {
        var payment = await Db.Payments.FindAsync(id);
        if (payment is null)
        {
            return NotFound();
        }

        if (payment.Status != PaymentStatus.Paid)
        {
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = DateTime.UtcNow;
            await Db.SaveChangesAsync();
            Success($"{payment.PaymentNumber} marked as paid.");
        }

        return RedirectToAction(nameof(Invoice), new { id = payment.ReservationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Refund(int id)
    {
        var payment = await Db.Payments.FindAsync(id);
        if (payment is null)
        {
            return NotFound();
        }

        if (payment.Status == PaymentStatus.Paid)
        {
            payment.Status = PaymentStatus.Refunded;
            await Db.SaveChangesAsync();
            Success($"{payment.PaymentNumber} refunded.");
        }

        return RedirectToAction(nameof(Invoice), new { id = payment.ReservationId });
    }

    private async Task<List<Reservation>> GetOpenReservationsAsync()
    {
        var reservations = await Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!)
            .Include(r => r.Payments)
            .Where(r => r.Status != ReservationStatus.Cancelled
                && r.Status != ReservationStatus.NoShow)
            .OrderByDescending(r => r.CheckInDate)
            .Take(250)
            .AsNoTracking()
            .ToListAsync();

        return reservations.Where(r => r.Balance > 0.009m).ToList();
    }

    private async Task<string> NextPaymentNumberAsync()
    {
        var prefix = $"PMT-{DateTime.Now:yyMMdd}-";

        for (var suffix = 1; suffix < 1000; suffix++)
        {
            var candidate = prefix + suffix.ToString("000");
            if (!await Db.Payments.AnyAsync(p => p.PaymentNumber == candidate))
            {
                return candidate;
            }
        }

        return prefix + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    }
}
