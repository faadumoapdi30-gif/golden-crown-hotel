using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace GoldenCrownHotel.Services;

public class SettingsService
{
    private const string CacheKey = "golden-crown-hotel-settings";
    private readonly HotelDbContext _db;
    private readonly IMemoryCache _cache;

    public SettingsService(HotelDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<HotelSettings> GetAsync()
    {
        if (_cache.TryGetValue(CacheKey, out HotelSettings? cached) && cached is not null)
        {
            return cached;
        }

        var values = await _db.Settings
            .AsNoTracking()
            .ToDictionaryAsync(s => s.Key, s => s.Value ?? string.Empty);

        var settings = Map(values);
        _cache.Set(CacheKey, settings, TimeSpan.FromMinutes(10));
        Money.Symbol = settings.CurrencySymbol;
        return settings;
    }

    public async Task SaveAsync(SettingsViewModel model)
    {
        var map = new Dictionary<string, string>
        {
            ["Hotel.Name"] = model.HotelName,
            ["Hotel.Tagline"] = model.Tagline,
            ["Hotel.Address"] = model.Address,
            ["Hotel.Phone"] = model.Phone,
            ["Hotel.Email"] = model.Email,
            ["Hotel.Website"] = model.Website,
            ["Hotel.CurrencySymbol"] = model.CurrencySymbol,
            ["Hotel.TaxRate"] = model.TaxRate.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Hotel.CheckInTime"] = model.CheckInTime,
            ["Hotel.CheckOutTime"] = model.CheckOutTime
        };

        var existing = await _db.Settings.ToListAsync();
        foreach (var (key, value) in map)
        {
            var setting = existing.FirstOrDefault(s => s.Key == key);
            if (setting is null)
            {
                _db.Settings.Add(new Setting { Key = key, Value = value, Group = "Hotel" });
            }
            else
            {
                setting.Value = value;
            }
        }

        await _db.SaveChangesAsync();
        _cache.Remove(CacheKey);
        Money.Symbol = model.CurrencySymbol;
    }

    private static HotelSettings Map(IReadOnlyDictionary<string, string> values)
    {
        var defaults = HotelSettings.Default;

        string Read(string key, string fallback) =>
            values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

        var tax = defaults.TaxRate;
        if (values.TryGetValue("Hotel.TaxRate", out var taxRaw)
            && decimal.TryParse(taxRaw, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            tax = parsed;
        }

        return new HotelSettings(
            Read("Hotel.Name", defaults.Name),
            Read("Hotel.Tagline", defaults.Tagline),
            Read("Hotel.Address", defaults.Address),
            Read("Hotel.Phone", defaults.Phone),
            Read("Hotel.Email", defaults.Email),
            Read("Hotel.Website", defaults.Website),
            Read("Hotel.CurrencySymbol", defaults.CurrencySymbol),
            tax,
            Read("Hotel.CheckInTime", defaults.CheckInTime),
            Read("Hotel.CheckOutTime", defaults.CheckOutTime));
    }
}
