using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.Management)]
public class RoomsController : BaseController
{
    public RoomsController(HotelDbContext db) : base(db)
    {
    }

    public async Task<IActionResult> Index(string? q, RoomStatus? status, int? typeId, bool includeInactive = false)
    {
        var query = Db.Rooms
            .Include(r => r.RoomType)
            .AsNoTracking()
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(r => r.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(r => r.RoomNumber.Contains(term)
                || (r.RoomType != null && r.RoomType.Name.Contains(term)));
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status);
        }

        if (typeId.HasValue)
        {
            query = query.Where(r => r.RoomTypeId == typeId);
        }

        var rooms = await query
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .ToListAsync();

        var occupiedRoomIds = rooms.Where(r => r.Status == RoomStatus.Occupied).Select(r => r.Id).ToList();
        ViewBag.CurrentGuests = await Db.Reservations
            .Include(r => r.Customer)
            .Where(r => r.Status == ReservationStatus.CheckedIn && occupiedRoomIds.Contains(r.RoomId))
            .AsNoTracking()
            .ToListAsync();

        ViewBag.RoomTypes = await Db.RoomTypes.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync();
        ViewBag.Query = q;
        ViewBag.Status = status;
        ViewBag.TypeId = typeId;
        ViewBag.IncludeInactive = includeInactive;
        ViewBag.Statuses = Enum.GetValues<RoomStatus>();

        return View(rooms);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadRoomTypesAsync();
        return View(new Room { Floor = 1, Status = RoomStatus.Available, IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Room room)
    {
        room.RoomNumber = room.RoomNumber.Trim();
        room.Notes = room.Notes?.Trim();

        if (await Db.Rooms.AnyAsync(r => r.RoomNumber == room.RoomNumber))
        {
            ModelState.AddModelError(nameof(Room.RoomNumber), "That room number already exists.");
        }

        if (!await Db.RoomTypes.AnyAsync(t => t.Id == room.RoomTypeId))
        {
            ModelState.AddModelError(nameof(Room.RoomTypeId), "Select a valid room type.");
        }

        if (!ModelState.IsValid)
        {
            await LoadRoomTypesAsync();
            return View(room);
        }

        room.CreatedAt = DateTime.UtcNow;
        Db.Rooms.Add(room);
        await Db.SaveChangesAsync();

        Success($"Room {room.RoomNumber} added.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var room = await Db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        await LoadRoomTypesAsync();
        return View(room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Room form)
    {
        var room = await Db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        form.RoomNumber = form.RoomNumber.Trim();
        form.Notes = form.Notes?.Trim();

        if (await Db.Rooms.AnyAsync(r => r.RoomNumber == form.RoomNumber && r.Id != id))
        {
            ModelState.AddModelError(nameof(Room.RoomNumber), "That room number already exists.");
        }

        if (!await Db.RoomTypes.AnyAsync(t => t.Id == form.RoomTypeId))
        {
            ModelState.AddModelError(nameof(Room.RoomTypeId), "Select a valid room type.");
        }

        if (!ModelState.IsValid)
        {
            await LoadRoomTypesAsync();
            form.Id = id;
            return View(form);
        }

        room.RoomNumber = form.RoomNumber;
        room.Floor = form.Floor;
        room.RoomTypeId = form.RoomTypeId;
        room.Status = form.Status;
        room.Notes = form.Notes;
        room.IsActive = form.IsActive;

        await Db.SaveChangesAsync();
        Success($"Room {room.RoomNumber} updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, RoomStatus status)
    {
        var room = await Db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        if (status == RoomStatus.Occupied)
        {
            var hasGuest = await Db.Reservations.AnyAsync(r =>
                r.RoomId == id && r.Status == ReservationStatus.CheckedIn);
            if (!hasGuest)
            {
                Error("A room can only be marked occupied through check-in.");
                return RedirectToAction(nameof(Index));
            }
        }

        room.Status = status;
        await Db.SaveChangesAsync();
        Success($"Room {room.RoomNumber} marked {status.Label().ToLowerInvariant()}.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var room = await Db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        if (room.IsActive && await Db.Reservations.AnyAsync(r =>
                r.RoomId == id && r.Status == ReservationStatus.CheckedIn))
        {
            Error("Check out the current guest before retiring this room.");
            return RedirectToAction(nameof(Index));
        }

        room.IsActive = !room.IsActive;
        await Db.SaveChangesAsync();
        Success(room.IsActive ? $"Room {room.RoomNumber} is active again." : $"Room {room.RoomNumber} retired.");
        return RedirectToAction(nameof(Index), new { includeInactive = true });
    }

    private async Task LoadRoomTypesAsync()
    {
        ViewBag.RoomTypes = await Db.RoomTypes
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync();
    }
}
