using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.FrontOffice)]
public class CheckInController : BaseController
{
    private readonly ReservationService _reservations;

    public CheckInController(HotelDbContext db, ReservationService reservations) : base(db)
    {
        _reservations = reservations;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var arrivalsQuery = Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.CheckInDate <= today
                && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending));

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            arrivalsQuery = arrivalsQuery.Where(r => r.Reference.Contains(term)
                || (r.Customer != null && (r.Customer.FirstName.Contains(term) || r.Customer.LastName.Contains(term))));
        }

        var model = new FrontDeskViewModel
        {
            Arrivals = await arrivalsQuery
                .OrderBy(r => r.CheckInDate)
                .AsNoTracking()
                .ToListAsync(),
            InHouse = await Db.Reservations
                .Include(r => r.Customer)
                .Include(r => r.Room!).ThenInclude(room => room.RoomType)
                .Include(r => r.Payments)
                .Where(r => r.Status == ReservationStatus.CheckedIn)
                .OrderBy(r => r.CheckOutDate)
                .AsNoTracking()
                .ToListAsync(),
            ExpectedToday = await Db.Reservations.CountAsync(r =>
                r.CheckInDate == today
                && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending)),
            CheckedInToday = await Db.Reservations.CountAsync(r =>
                r.ActualCheckIn != null
                && r.ActualCheckIn.Value.Date == DateTime.Today
                && r.Status == ReservationStatus.CheckedIn)
        };

        ViewBag.Query = q;
        ViewBag.Stats = (await Db.Rooms.CountAsync(r => r.IsActive && r.Status == RoomStatus.Available),
            await Db.Rooms.CountAsync(r => r.IsActive && r.Status == RoomStatus.Cleaning));

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int id)
    {
        var result = await _reservations.CheckInAsync(id, CurrentUserName);
        if (result.Success)
        {
            Success(result.Message);
        }
        else
        {
            Error(result.Message);
        }

        return RedirectToAction(nameof(Index));
    }
}
