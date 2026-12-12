using System.Globalization;
using GoldenCrownHotel.Data;
using GoldenCrownHotel.Models;
using GoldenCrownHotel.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var culture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var connectionString = ConnectionStringResolver.Resolve(builder.Configuration);
var useInMemory = builder.Configuration.GetValue<bool>("Database:UseInMemory");

if (string.IsNullOrWhiteSpace(connectionString) && !useInMemory)
{
    if (builder.Environment.IsDevelopment())
    {
        // Local development without a database uses an in-memory store so the
        // full UI can be explored. Configure a connection string for PostgreSQL.
        useInMemory = true;
    }
    else
    {
        throw new InvalidOperationException(
            "No database configured. Set ConnectionStrings__DefaultConnection, " +
            "SUPABASE_CONNECTION_STRING or DATABASE_URL.");
    }
}

builder.Services.AddDbContext<HotelDbContext>(options =>
{
    if (useInMemory)
    {
        options.UseInMemoryDatabase("GoldenCrownHotel");
    }
    else
    {
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsAssembly(typeof(HotelDbContext).Assembly.GetName().Name));
    }

    if (builder.Environment.IsDevelopment())
    {
        options.EnableDetailedErrors();
    }
});

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<HotelDbContext>()
    .AddClaimsPrincipalFactory<ApplicationClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "GoldenCrown.Auth";
    options.Cookie.HttpOnly = true;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<ReservationService>();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<HotelSettingsFilter>();
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCodePage", "?code={0}");
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapGet("/health", () => Results.Json(new
{
    status = "healthy",
    application = "Golden Crown Hotel",
    utc = DateTime.UtcNow
}));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

var seedDemoData = builder.Configuration.GetValue<bool?>("Seed:DemoData")
    ?? app.Environment.IsDevelopment();

await DbInitializer.InitializeAsync(app.Services, seedDemoData);

app.Run();
