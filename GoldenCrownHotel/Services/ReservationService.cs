using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Services;

public record OperationResult(bool Success, string Message)
{
    public static OperationResult Ok(string message) => new(true, message);
    public static OperationResult Fail(string message) => new(false, message);
}

public class ReservationService
{
    private readonly HotelDbContext _db;
    private readonly AvailabilityService _availability;
    private readonly SettingsService _settings;

    public ReservationService(HotelDbContext db, AvailabilityService availability, SettingsService settings)
    {
        _db = db;
        _availability = availability;
        _settings = settings;
    }

    public async Task PopulateFormAsync(ReservationFormViewModel model)
    {
        model.Customers = await _db.Customers
            .Where(c => c.IsActive || c.Id == model.CustomerId)
            .OrderBy(c => c.FirstName).ThenBy(c => c.LastName)
            .AsNoTracking()
            .ToListAsync();

        var options = await _availability.GetAvailableRoomsAsync(
            model.CheckInDate, model.CheckOutDate, model.Id == 0 ? null : model.Id);

        var currentRoomId = model.RoomId;
        if (currentRoomId > 0 && options.All(o => o.Id != currentRoomId))
        {
            var current = await _db.Rooms.AsNoTracking()
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == currentRoomId);

            if (current is not null)
            {
                options.Insert(0, new RoomOption
                {
                    Id = current.Id,
                    RoomNumber = current.RoomNumber,
                    TypeName = current.RoomType?.Name ?? "Unassigned",
                    Rate = current.RoomType?.BasePrice ?? 0,
                    Capacity = current.RoomType?.Capacity ?? 2
                });
            }
        }

        model.Rooms = options;
        model.TaxRate = (await _settings.GetAsync()).TaxRate;
    }

    public async Task<string> GenerateReferenceAsync()
    {
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var candidate = $"GCH-{DateTime.Now:yyMMdd}-{Random.Shared.Next(1000, 9999)}";
            if (!await _db.Reservations.AnyAsync(r => r.Reference == candidate))
            {
                return candidate;
            }
        }

        return $"GCH-{DateTime.Now:yyMMdd}-{Guid.NewGuid():N}"[..20];
    }

    public async Task<OperationResult> CreateAsync(ReservationFormViewModel model, string userName)
    {
        var validation = await ValidateAsync(model, isNew: true);
        if (!validation.Success)
        {
            return validation;
        }

        var room = await _db.Rooms.Include(r => r.RoomType).FirstAsync(r => r.Id == model.RoomId);
        var rate = room.RoomType?.BasePrice ?? 0;
        var taxRate = (await _settings.GetAsync()).TaxRate;
        var nights = model.Nights;
        var subtotal = rate * nights;
        var tax = Math.Round(subtotal * taxRate / 100m, 2);

        var reservation = new Reservation
        {
            Reference = await GenerateReferenceAsync(),
            CustomerId = model.CustomerId,
            RoomId = model.RoomId,
            CheckInDate = model.CheckInDate,
            CheckOutDate = model.CheckOutDate,
            Adults = model.Adults,
            Children = model.Children,
            Status = model.Status is ReservationStatus.Pending or ReservationStatus.Confirmed
                ? model.Status
                : ReservationStatus.Confirmed,
            RoomRate = rate,
            TaxAmount = tax,
            TotalAmount = subtotal + tax,
            Notes = model.Notes,
            CreatedBy = userName,
            CreatedAt = DateTime.UtcNow
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        return OperationResult.Ok($"{reservation.Reference} created for {model.CheckInDate:dd MMM} – {model.CheckOutDate:dd MMM}.");
    }

    public async Task<OperationResult> UpdateAsync(ReservationFormViewModel model)
    {
        var reservation = await _db.Reservations.FirstOrDefaultAsync(r => r.Id == model.Id);
        if (reservation is null)
        {
            return OperationResult.Fail("Reservation not found.");
        }

        if (reservation.Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed))
        {
            return OperationResult.Fail("Only pending or confirmed reservations can be edited.");
        }

        var validation = await ValidateAsync(model, isNew: false);
        if (!validation.Success)
        {
            return validation;
        }

        var room = await _db.Rooms.Include(r => r.RoomType).FirstAsync(r => r.Id == model.RoomId);
        var rate = room.RoomType?.BasePrice ?? 0;
        var taxRate = (await _settings.GetAsync()).TaxRate;
        var subtotal = rate * model.Nights;
        var tax = Math.Round(subtotal * taxRate / 100m, 2);

        reservation.CustomerId = model.CustomerId;
        reservation.RoomId = model.RoomId;
        reservation.CheckInDate = model.CheckInDate;
        reservation.CheckOutDate = model.CheckOutDate;
        reservation.Adults = model.Adults;
        reservation.Children = model.Children;
        reservation.Status = model.Status;
        reservation.Notes = model.Notes;
        reservation.RoomRate = rate;
        reservation.TaxAmount = tax;
        reservation.TotalAmount = subtotal + tax;

        await _db.SaveChangesAsync();
        return OperationResult.Ok($"Reservation {reservation.Reference} updated.");
    }

    public async Task<OperationResult> CheckInAsync(int id, string userName)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Room)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
        {
            return OperationResult.Fail("Reservation not found.");
        }

        if (reservation.Status is ReservationStatus.CheckedIn)
        {
            return OperationResult.Fail("Guest is already checked in.");
        }

        if (reservation.Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed))
        {
            return OperationResult.Fail($"A {reservation.Status.Label().ToLowerInvariant()} reservation cannot be checked in.");
        }

        if (reservation.Room is null)
        {
            return OperationResult.Fail("This reservation has no room assigned.");
        }

        if (reservation.Room.Status == RoomStatus.Occupied)
        {
            var occupiedByOther = await _db.Reservations.AnyAsync(r =>
                r.Id != reservation.Id && r.RoomId == reservation.RoomId
                && r.Status == ReservationStatus.CheckedIn);
            if (occupiedByOther)
            {
                return OperationResult.Fail($"Room {reservation.Room.RoomNumber} is currently occupied by another guest.");
            }
        }

        reservation.Status = ReservationStatus.CheckedIn;
        reservation.ActualCheckIn = DateTime.UtcNow;
        reservation.Room.Status = RoomStatus.Occupied;

        // Close any stale cleaning task for this room.
        var cleaning = await _db.HousekeepingTasks
            .Where(t => t.RoomId == reservation.RoomId
                && (t.Status == HousekeepingStatus.Pending || t.Status == HousekeepingStatus.InProgress))
            .ToListAsync();
        foreach (var task in cleaning)
        {
            task.Status = HousekeepingStatus.Completed;
            task.CompletedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return OperationResult.Ok(
            $"{reservation.Customer?.FullName ?? "Guest"} checked into room {reservation.Room.RoomNumber}.");
    }

    public async Task<OperationResult> CheckOutAsync(int id, string userName)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Room)
            .Include(r => r.Customer)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
        {
            return OperationResult.Fail("Reservation not found.");
        }

        if (reservation.Status != ReservationStatus.CheckedIn)
        {
            return OperationResult.Fail("Only in-house guests can be checked out.");
        }

        reservation.Status = ReservationStatus.CheckedOut;
        reservation.ActualCheckOut = DateTime.UtcNow;

        if (reservation.Room is not null)
        {
            reservation.Room.Status = RoomStatus.Cleaning;

            var alreadyQueued = await _db.HousekeepingTasks.AnyAsync(t =>
                t.RoomId == reservation.RoomId
                && t.TaskType == HousekeepingTaskType.DepartureClean
                && (t.Status == HousekeepingStatus.Pending || t.Status == HousekeepingStatus.InProgress));

            if (!alreadyQueued)
            {
                _db.HousekeepingTasks.Add(new HousekeepingTask
                {
                    RoomId = reservation.RoomId,
                    TaskType = HousekeepingTaskType.DepartureClean,
                    Priority = HousekeepingPriority.High,
                    Status = HousekeepingStatus.Pending,
                    ScheduledFor = DateOnly.FromDateTime(DateTime.Today),
                    Notes = $"Departure clean after {reservation.Customer?.FullName ?? "guest"} checked out."
                });
            }
        }

        await _db.SaveChangesAsync();

        var balance = reservation.Balance;
        var suffix = balance > 0
            ? $" Outstanding balance: {Money.Format(balance)}."
            : " Account settled.";

        return OperationResult.Ok($"Guest checked out successfully. Room released to housekeeping.{suffix}");
    }

    public async Task<OperationResult> CancelAsync(int id)
    {
        var reservation = await _db.Reservations.Include(r => r.Room).FirstOrDefaultAsync(r => r.Id == id);
        if (reservation is null)
        {
            return OperationResult.Fail("Reservation not found.");
        }

        if (reservation.Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed))
        {
            return OperationResult.Fail("Only pending or confirmed reservations can be cancelled.");
        }

        reservation.Status = ReservationStatus.Cancelled;
        await _db.SaveChangesAsync();
        return OperationResult.Ok($"Reservation {reservation.Reference} cancelled.");
    }

    private async Task<OperationResult> ValidateAsync(ReservationFormViewModel model, bool isNew)
    {
        if (model.CheckOutDate <= model.CheckInDate)
        {
            return OperationResult.Fail("Check-out date must be after the check-in date.");
        }

        if (isNew && model.CheckInDate < DateOnly.FromDateTime(DateTime.Today))
        {
            return OperationResult.Fail("The check-in date cannot be in the past.");
        }

        var customerExists = await _db.Customers.AnyAsync(c => c.Id == model.CustomerId);
        if (!customerExists)
        {
            return OperationResult.Fail("Select a valid customer.");
        }

        var room = await _db.Rooms.AsNoTracking().Include(r => r.RoomType)
            .FirstOrDefaultAsync(r => r.Id == model.RoomId);
        if (room is null)
        {
            return OperationResult.Fail("Select a valid room.");
        }

        if (model.Adults + model.Children > (room.RoomType?.Capacity ?? 2))
        {
            return OperationResult.Fail(
                $"Room {room.RoomNumber} sleeps up to {room.RoomType?.Capacity ?? 2} guests. " +
                "Choose a bigger room or reduce the guest count.");
        }

        var available = await _availability.IsRoomAvailableAsync(
            model.RoomId, model.CheckInDate, model.CheckOutDate,
            isNew ? null : model.Id);

        if (!available)
        {
            return OperationResult.Fail($"Room {room.RoomNumber} is not available for those dates.");
        }

        return OperationResult.Ok(string.Empty);
    }
}
