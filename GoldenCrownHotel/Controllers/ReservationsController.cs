using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.FrontOffice)]
public class ReservationsController : BaseController
{
    private const int PageSize = 10;
    private readonly ReservationService _reservations;
    private readonly AvailabilityService _availability;

    public ReservationsController(
        HotelDbContext db,
        ReservationService reservations,
        AvailabilityService availability) : base(db)
    {
        _reservations = reservations;
        _availability = availability;
    }

    public async Task<IActionResult> Index(
        string? q, ReservationStatus? status, DateOnly? from, DateOnly? to, int page = 1)
    {
        page = Math.Max(1, page);

        var query = Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(r => r.Reference.Contains(term)
                || (r.Customer != null && (r.Customer.FirstName.Contains(term)
                    || r.Customer.LastName.Contains(term)
                    || r.Customer.Phone.Contains(term))));
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status);
        }

        if (from.HasValue)
        {
            query = query.Where(r => r.CheckInDate >= from);
        }

        if (to.HasValue)
        {
            query = query.Where(r => r.CheckOutDate <= to);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(r => r.CheckInDate)
            .ThenByDescending(r => r.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Query = q;
        ViewBag.Status = status;
        ViewBag.From = from;
        ViewBag.To = to;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        ViewBag.Total = total;
        ViewBag.Statuses = Enum.GetValues<ReservationStatus>();

        var today = DateOnly.FromDateTime(DateTime.Today);
        ViewBag.Today = today;

        return View(items);
    }

    public async Task<IActionResult> Details(int id)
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

        return View(reservation);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? customerId, int? roomId)
    {
        var model = new ReservationFormViewModel
        {
            CheckInDate = DateOnly.FromDateTime(DateTime.Today),
            CheckOutDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        if (customerId.HasValue)
        {
            model.CustomerId = customerId.Value;
        }

        if (roomId.HasValue)
        {
            model.RoomId = roomId.Value;
            var room = await Db.Rooms.Include(r => r.RoomType).AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == roomId);
            if (room?.RoomType is not null)
            {
                model.RoomRate = room.RoomType.BasePrice;
            }
        }

        await _reservations.PopulateFormAsync(model);

        if (model.RoomId > 0)
        {
            model.RoomRate = model.Rooms.FirstOrDefault(r => r.Id == model.RoomId)?.Rate ?? model.RoomRate;
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationFormViewModel model)
    {
        if (model.CheckOutDate <= model.CheckInDate)
        {
            ModelState.AddModelError(nameof(model.CheckOutDate), "Check-out must be after check-in.");
        }

        if (!ModelState.IsValid)
        {
            await _reservations.PopulateFormAsync(model);
            return View(model);
        }

        var result = await _reservations.CreateAsync(model, CurrentUserName);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await _reservations.PopulateFormAsync(model);
            return View(model);
        }

        Success(result.Message);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await Db.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (reservation is null)
        {
            return NotFound();
        }

        if (reservation.Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed))
        {
            Error("Only pending or confirmed reservations can be edited.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new ReservationFormViewModel
        {
            Id = reservation.Id,
            CustomerId = reservation.CustomerId,
            RoomId = reservation.RoomId,
            CheckInDate = reservation.CheckInDate,
            CheckOutDate = reservation.CheckOutDate,
            Adults = reservation.Adults,
            Children = reservation.Children,
            Status = reservation.Status,
            Notes = reservation.Notes,
            RoomRate = reservation.RoomRate
        };

        await _reservations.PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationFormViewModel model)
    {
        model.Id = id;

        if (model.CheckOutDate <= model.CheckInDate)
        {
            ModelState.AddModelError(nameof(model.CheckOutDate), "Check-out must be after check-in.");
        }

        if (!ModelState.IsValid)
        {
            await _reservations.PopulateFormAsync(model);
            return View(model);
        }

        var result = await _reservations.UpdateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await _reservations.PopulateFormAsync(model);
            return View(model);
        }

        Success(result.Message);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _reservations.CancelAsync(id);
        if (result.Success)
        {
            Success(result.Message);
        }
        else
        {
            Error(result.Message);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> AvailableRooms(DateOnly checkIn, DateOnly checkOut, int? excludeId)
    {
        var rooms = await _availability.GetAvailableRoomsAsync(checkIn, checkOut, excludeId);
        return Json(rooms);
    }
}
