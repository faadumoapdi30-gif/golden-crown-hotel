using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GoldenCrownHotel.Services;

/// <summary>
/// Makes hotel branding available to every view (layout, invoices, footer...).
/// </summary>
public class HotelSettingsFilter : IAsyncResultFilter
{
    private readonly SettingsService _settings;

    public HotelSettingsFilter(SettingsService settings)
    {
        _settings = settings;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ViewResult viewResult)
        {
            var settings = await _settings.GetAsync();
            viewResult.ViewData["Hotel"] = settings;
            viewResult.ViewData["Currency"] = settings.CurrencySymbol;
        }

        await next();
    }
}
