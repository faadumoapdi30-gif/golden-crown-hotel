using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.FrontOffice)]
public class CustomersController : BaseController
{
    public CustomersController(HotelDbContext db) : base(db)
    {
    }

    public async Task<IActionResult> Index(string? q, bool includeInactive = false)
    {
        var query = Db.Customers.AsNoTracking().AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(c => c.FirstName.Contains(term)
                || c.LastName.Contains(term)
                || c.Phone.Contains(term)
                || (c.Email != null && c.Email.Contains(term)));
        }

        var customers = await query
            .OrderBy(c => c.FirstName).ThenBy(c => c.LastName)
            .Take(250)
            .ToListAsync();

        var ids = customers.Select(c => c.Id).ToList();

        var stays = await Db.Reservations
            .Where(r => ids.Contains(r.CustomerId)
                && (r.Status == ReservationStatus.CheckedIn || r.Status == ReservationStatus.CheckedOut))
            .GroupBy(r => r.CustomerId)
            .Select(g => new { CustomerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Count);

        var spent = await Db.Payments
            .Where(p => p.Status == PaymentStatus.Paid && ids.Contains(p.Reservation!.CustomerId))
            .GroupBy(p => p.Reservation!.CustomerId)
            .Select(g => new { CustomerId = g.Key, Total = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Total);

        ViewBag.Stays = stays;
        ViewBag.Spent = spent;
        ViewBag.Query = q;
        ViewBag.IncludeInactive = includeInactive;

        return View(customers);
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await Db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
        {
            return NotFound();
        }

        var reservations = await Db.Reservations
            .Include(r => r.Room!).ThenInclude(room => room.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.CustomerId == id)
            .OrderByDescending(r => r.CheckInDate)
            .AsNoTracking()
            .ToListAsync();

        var model = new CustomerDetailsViewModel
        {
            Customer = customer,
            Reservations = reservations,
            Stays = reservations.Count(r =>
                r.Status is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut),
            TotalSpent = reservations.SelectMany(r => r.Payments)
                .Where(p => p.Status == PaymentStatus.Paid)
                .Sum(p => p.Amount),
            Outstanding = reservations
                .Where(r => r.Status is ReservationStatus.Pending
                    or ReservationStatus.Confirmed or ReservationStatus.CheckedIn)
                .Sum(r => r.Balance)
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new Customer());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer model)
    {
        model.FirstName = model.FirstName.Trim();
        model.LastName = model.LastName.Trim();
        model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim().ToLowerInvariant();

        if (model.Email is not null && await Db.Customers.AnyAsync(c => c.Email == model.Email))
        {
            ModelState.AddModelError(nameof(Customer.Email), "A customer with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.CreatedAt = DateTime.UtcNow;
        Db.Customers.Add(model);
        await Db.SaveChangesAsync();

        Success($"{model.FullName} added to the guest directory.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var customer = await Db.Customers.FindAsync(id);
        return customer is null ? NotFound() : View(customer);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Customer form)
    {
        var customer = await Db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        form.Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim().ToLowerInvariant();

        if (form.Email is not null
            && await Db.Customers.AnyAsync(c => c.Email == form.Email && c.Id != id))
        {
            ModelState.AddModelError(nameof(Customer.Email), "A customer with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View(form);
        }

        customer.FirstName = form.FirstName.Trim();
        customer.LastName = form.LastName.Trim();
        customer.Email = form.Email;
        customer.Phone = form.Phone.Trim();
        customer.Nationality = form.Nationality;
        customer.IdNumber = form.IdNumber;
        customer.Address = form.Address;
        customer.City = form.City;
        customer.Country = form.Country;
        customer.DateOfBirth = form.DateOfBirth;
        customer.Notes = form.Notes;
        customer.IsActive = form.IsActive;

        await Db.SaveChangesAsync();
        Success($"{customer.FullName} updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var customer = await Db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        if (customer.IsActive && await Db.Reservations.AnyAsync(r => r.CustomerId == id
                && (r.Status == ReservationStatus.Pending
                    || r.Status == ReservationStatus.Confirmed
                    || r.Status == ReservationStatus.CheckedIn)))
        {
            Error("This guest has an active reservation and cannot be deactivated.");
            return RedirectToAction(nameof(Details), new { id });
        }

        customer.IsActive = !customer.IsActive;
        await Db.SaveChangesAsync();
        Success(customer.IsActive ? "Guest reactivated." : "Guest archived.");
        return RedirectToAction(nameof(Index), new { includeInactive = true });
    }
}
