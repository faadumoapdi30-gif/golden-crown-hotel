using System.Security.Claims;
using GoldenCrownHotel.Data;
using Microsoft.AspNetCore.Mvc;

namespace GoldenCrownHotel.Controllers;

public abstract class BaseController : Controller
{
    protected readonly HotelDbContext Db;

    protected BaseController(HotelDbContext db)
    {
        Db = db;
    }

    protected string CurrentUserName => User.Identity?.Name ?? "System";

    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    protected void Success(string message) => TempData["Success"] = message;

    protected void Error(string message) => TempData["Error"] = message;
}
