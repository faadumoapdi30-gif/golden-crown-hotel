using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class HousekeepingController : BaseController
{
    public HousekeepingController(HotelDbContext db) : base(db)
    {
    }

    public async Task<IActionResult> Index(
        HousekeepingStatus? status, HousekeepingPriority? priority, string? q, DateOnly? date)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var query = Db.HousekeepingTasks
            .Include(t => t.Room!).ThenInclude(room => room.RoomType)
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority);
        }

        if (date.HasValue)
        {
            query = query.Where(t => t.ScheduledFor == date);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(t => (t.AssignedTo != null && t.AssignedTo.Contains(term))
                || (t.Room != null && t.Room.RoomNumber.Contains(term)));
        }

        var tasks = await query
            .OrderBy(t => t.Status)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.ScheduledFor)
            .ToListAsync();

        var model = new HousekeepingBoardViewModel
        {
            Tasks = tasks,
            Rooms = await Db.Rooms
                .Include(r => r.RoomType)
                .Where(r => r.IsActive)
                .OrderBy(r => r.RoomNumber)
                .AsNoTracking()
                .ToListAsync(),
            Pending = await Db.HousekeepingTasks.CountAsync(t => t.Status == HousekeepingStatus.Pending),
            InProgress = await Db.HousekeepingTasks.CountAsync(t => t.Status == HousekeepingStatus.InProgress),
            CompletedToday = await Db.HousekeepingTasks.CountAsync(t =>
                t.CompletedAt != null && t.CompletedAt.Value.Date == DateTime.Today),
            Overdue = await Db.HousekeepingTasks.CountAsync(t =>
                t.ScheduledFor < today
                && t.Status != HousekeepingStatus.Completed
                && t.Status != HousekeepingStatus.Inspected),
            Staff = await Db.HousekeepingTasks
                .Where(t => t.AssignedTo != null && t.AssignedTo != "")
                .Select(t => t.AssignedTo!)
                .Distinct()
                .OrderBy(name => name)
                .ToListAsync()
        };

        ViewBag.Status = status;
        ViewBag.Priority = priority;
        ViewBag.Query = q;
        ViewBag.Date = date;
        ViewBag.Today = today;
        ViewBag.Statuses = Enum.GetValues<HousekeepingStatus>();
        ViewBag.Priorities = Enum.GetValues<HousekeepingPriority>();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? roomId)
    {
        await LoadRoomsAsync();
        return View(new HousekeepingTask
        {
            RoomId = roomId ?? 0,
            ScheduledFor = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HousekeepingTask model)
    {
        await ValidateRoomAsync(model);

        if (!ModelState.IsValid)
        {
            await LoadRoomsAsync();
            return View(model);
        }

        model.CreatedAt = DateTime.UtcNow;
        Db.HousekeepingTasks.Add(model);

        await ApplyRoomStatusAsync(model);

        await Db.SaveChangesAsync();
        Success($"Task scheduled for room {(await Db.Rooms.FindAsync(model.RoomId))?.RoomNumber}.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var task = await Db.HousekeepingTasks.FindAsync(id);
        if (task is null)
        {
            return NotFound();
        }

        await LoadRoomsAsync();
        return View(task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HousekeepingTask form)
    {
        var task = await Db.HousekeepingTasks.Include(t => t.Room).FirstOrDefaultAsync(t => t.Id == id);
        if (task is null)
        {
            return NotFound();
        }

        await ValidateRoomAsync(form);

        if (!ModelState.IsValid)
        {
            await LoadRoomsAsync();
            form.Id = id;
            return View(form);
        }

        task.RoomId = form.RoomId;
        task.TaskType = form.TaskType;
        task.Priority = form.Priority;
        task.Status = form.Status;
        task.AssignedTo = form.AssignedTo;
        task.ScheduledFor = form.ScheduledFor;
        task.Notes = form.Notes;

        if (form.Status is HousekeepingStatus.Completed or HousekeepingStatus.Inspected)
        {
            task.CompletedAt ??= DateTime.UtcNow;
        }
        else
        {
            task.CompletedAt = null;
        }

        await ApplyRoomStatusAsync(task);
        await Db.SaveChangesAsync();

        Success("Housekeeping task updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, HousekeepingStatus status)
    {
        var task = await Db.HousekeepingTasks.FindAsync(id);
        if (task is null)
        {
            return NotFound();
        }

        task.Status = status;
        if (status is HousekeepingStatus.Completed or HousekeepingStatus.Inspected)
        {
            task.CompletedAt ??= DateTime.UtcNow;
        }
        else
        {
            task.CompletedAt = null;
        }

        await ApplyRoomStatusAsync(task);
        await Db.SaveChangesAsync();

        Success($"Task marked {status.ToString().ToLowerInvariant()}.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var task = await Db.HousekeepingTasks.FindAsync(id);
        if (task is null)
        {
            return NotFound();
        }

        Db.HousekeepingTasks.Remove(task);
        await Db.SaveChangesAsync();
        Success("Task removed.");
        return RedirectToAction(nameof(Index));
    }

    private async Task ApplyRoomStatusAsync(HousekeepingTask task)
    {
        var room = await Db.Rooms.FindAsync(task.RoomId);
        if (room is null)
        {
            return;
        }

        if (task.Status is HousekeepingStatus.Completed or HousekeepingStatus.Inspected)
        {
            if (room.Status == RoomStatus.Cleaning
                && !await Db.Reservations.AnyAsync(r =>
                    r.RoomId == room.Id && r.Status == ReservationStatus.CheckedIn))
            {
                room.Status = RoomStatus.Available;
            }

            if (room.Status == RoomStatus.Maintenance
                && task.TaskType == HousekeepingTaskType.Maintenance)
            {
                room.Status = RoomStatus.Available;
            }
        }
        else if (task.TaskType == HousekeepingTaskType.Maintenance
            && room.Status == RoomStatus.Available)
        {
            room.Status = RoomStatus.Maintenance;
        }
        else if (task.TaskType is HousekeepingTaskType.DepartureClean or HousekeepingTaskType.DeepClean
            && room.Status == RoomStatus.Available)
        {
            room.Status = RoomStatus.Cleaning;
        }
    }

    private async Task ValidateRoomAsync(HousekeepingTask model)
    {
        if (!await Db.Rooms.AnyAsync(r => r.Id == model.RoomId && r.IsActive))
        {
            ModelState.AddModelError(nameof(HousekeepingTask.RoomId), "Select an active room.");
        }
    }

    private async Task LoadRoomsAsync()
    {
        ViewBag.Rooms = await Db.Rooms
            .Include(r => r.RoomType)
            .Where(r => r.IsActive)
            .OrderBy(r => r.RoomNumber)
            .AsNoTracking()
            .ToListAsync();
    }
}
