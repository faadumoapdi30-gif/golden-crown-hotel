using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Services;

public class AvailabilityService
{
    private readonly HotelDbContext _db;

    public AvailabilityService(HotelDbContext db)
    {
        _db = db;
    }

    public IQueryable<Reservation> BlockingReservations(DateOnly checkIn, DateOnly checkOut) =>
        _db.Reservations.Where(r =>
            r.CheckInDate < checkOut
            && r.CheckOutDate > checkIn
            && (r.Status == ReservationStatus.Pending
                || r.Status == ReservationStatus.Confirmed
                || r.Status == ReservationStatus.CheckedIn));

    public async Task<bool> IsRoomAvailableAsync(
        int roomId, DateOnly checkIn, DateOnly checkOut, int? excludeReservationId = null)
    {
        var room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roomId);
        if (room is null || !room.IsActive
            || room.Status is RoomStatus.Maintenance or RoomStatus.OutOfService)
        {
            return false;
        }

        var query = BlockingReservations(checkIn, checkOut).Where(r => r.RoomId == roomId);

        if (excludeReservationId.HasValue)
        {
            query = query.Where(r => r.Id != excludeReservationId.Value);
        }

        return !await query.AnyAsync();
    }

    public async Task<List<RoomOption>> GetAvailableRoomsAsync(
        DateOnly checkIn, DateOnly checkOut, int? excludeReservationId = null)
    {
        if (checkOut <= checkIn)
        {
            return [];
        }

        var blockedIds = await BlockingReservations(checkIn, checkOut)
            .Where(r => excludeReservationId == null || r.Id != excludeReservationId.Value)
            .Select(r => r.RoomId)
            .Distinct()
            .ToListAsync();

        var rooms = await _db.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .Where(r => r.IsActive
                && r.Status != RoomStatus.Maintenance
                && r.Status != RoomStatus.OutOfService
                && !blockedIds.Contains(r.Id))
            .OrderBy(r => r.RoomNumber)
            .ToListAsync();

        return rooms.Select(r => new RoomOption
        {
            Id = r.Id,
            RoomNumber = r.RoomNumber,
            TypeName = r.RoomType?.Name ?? "Unassigned",
            Rate = r.RoomType?.BasePrice ?? 0,
            Capacity = r.RoomType?.Capacity ?? 2
        }).ToList();
    }
}
