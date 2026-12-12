using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.Management)]
public class RoomTypesController : BaseController
{
    public RoomTypesController(HotelDbContext db) : base(db)
    {
    }

    public async Task<IActionResult> Index()
    {
        var types = await Db.RoomTypes
            .Include(t => t.Rooms)
            .OrderByDescending(t => t.BasePrice)
            .AsNoTracking()
            .ToListAsync();
        return View(types);
    }

    [HttpGet]
    public IActionResult Create() => View(new RoomType { Capacity = 2, IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomType model)
    {
        if (await Db.RoomTypes.AnyAsync(t => t.Name == model.Name))
        {
            ModelState.AddModelError(nameof(RoomType.Name), "A room type with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.CreatedAt = DateTime.UtcNow;
        Db.RoomTypes.Add(model);
        await Db.SaveChangesAsync();

        Success($"Room type “{model.Name}” created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var type = await Db.RoomTypes.FindAsync(id);
        return type is null ? NotFound() : View(type);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoomType form)
    {
        var type = await Db.RoomTypes.FindAsync(id);
        if (type is null)
        {
            return NotFound();
        }

        if (await Db.RoomTypes.AnyAsync(t => t.Name == form.Name && t.Id != id))
        {
            ModelState.AddModelError(nameof(RoomType.Name), "A room type with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View(form);
        }

        type.Name = form.Name;
        type.Description = form.Description;
        type.BasePrice = form.BasePrice;
        type.Capacity = form.Capacity;
        type.BedType = form.BedType;
        type.SizeSqm = form.SizeSqm;
        type.Amenities = form.Amenities;
        type.ImageUrl = form.ImageUrl;
        type.IsActive = form.IsActive;

        await Db.SaveChangesAsync();
        Success($"Room type “{type.Name}” updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var type = await Db.RoomTypes.Include(t => t.Rooms).FirstOrDefaultAsync(t => t.Id == id);
        if (type is null)
        {
            return NotFound();
        }

        if (type.Rooms.Count > 0)
        {
            Error("This room type still has rooms assigned. Move or retire those rooms first.");
            return RedirectToAction(nameof(Index));
        }

        Db.RoomTypes.Remove(type);
        await Db.SaveChangesAsync();
        Success($"Room type “{type.Name}” deleted.");
        return RedirectToAction(nameof(Index));
    }
}
