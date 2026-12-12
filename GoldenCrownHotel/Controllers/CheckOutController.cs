using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.FrontOffice)]
public class CheckOutController : BaseController
{
    private readonly ReservationService _reservations;

    public CheckOutController(HotelDbContext db, ReservationService reservations) : base(db)
    {
        _reservations = reservations;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var inHouseQuery = Db.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.Status == ReservationStatus.CheckedIn);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            inHouseQuery = inHouseQuery.Where(r => r.Reference.Contains(term)
                || (r.Customer != null && (r.Customer.FirstName.Contains(term) || r.Customer.LastName.Contains(term)))
                || (r.Room != null && r.Room.RoomNumber.Contains(term)));
        }

        var inHouse = await inHouseQuery
            .OrderBy(r => r.CheckOutDate)
            .AsNoTracking()
            .ToListAsync();

        var model = new FrontDeskViewModel
        {
            InHouse = inHouse,
            Departures = inHouse.Where(r => r.CheckOutDate <= today).ToList(),
            DueOutToday = inHouse.Count(r => r.CheckOutDate == today),
            CheckedOutToday = await Db.Reservations.CountAsync(r =>
                r.ActualCheckOut != null
                && r.ActualCheckOut.Value.Date == DateTime.Today
                && r.Status == ReservationStatus.CheckedOut)
        };

        ViewBag.Query = q;
        ViewBag.Today = today;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int id)
    {
        var result = await _reservations.CheckOutAsync(id, CurrentUserName);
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
