using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    private readonly HotelDbContext _db;

    public HomeController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var roomTypes = await _db.RoomTypes
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderByDescending(t => t.BasePrice)
            .Take(3)
            .ToListAsync();

        var stats = new
        {
            Rooms = await _db.Rooms.CountAsync(r => r.IsActive),
            Guests = await _db.Customers.CountAsync(),
            Stays = await _db.Reservations.CountAsync(r =>
                r.Status == ReservationStatus.CheckedOut || r.Status == ReservationStatus.CheckedIn)
        };

        ViewBag.Stats = stats;
        ViewBag.IsAuthenticated = User.Identity?.IsAuthenticated == true;
        return View(roomTypes);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    public IActionResult StatusCodePage(int code)
    {
        ViewData["Code"] = code;
        ViewData["Title"] = code switch
        {
            404 => "Page not found",
            403 => "Access denied",
            500 => "Something went wrong",
            _ => "Request unavailable"
        };
        return View("StatusCode");
    }
}
