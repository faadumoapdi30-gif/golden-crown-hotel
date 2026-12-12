using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, bool seedDemoData)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("DbInitializer");

        if (db.Database.IsRelational())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }

        await SeedRolesAsync(scope.ServiceProvider);
        await SeedUsersAsync(scope.ServiceProvider, configuration);
        await SeedSettingsAsync(db);

        if (seedDemoData && !await db.RoomTypes.AnyAsync())
        {
            logger.LogInformation("Seeding demo hotel data...");
            await SeedDemoDataAsync(db);
        }

        logger.LogInformation("Database initialization complete.");
    }

    private static async Task SeedRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedUsersAsync(IServiceProvider services, IConfiguration configuration)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@goldencrown.com";
        var adminPassword = configuration["Seed:AdminPassword"] ?? "Admin@12345";
        var staffPassword = configuration["Seed:StaffPassword"] ?? "Staff@12345";

        await EnsureUserAsync(userManager, adminEmail, "Amina Yusuf", "General Manager", AppRoles.Admin, adminPassword);
        await EnsureUserAsync(userManager, "manager@goldencrown.com", "Daniel Kimani", "Operations Manager", AppRoles.Manager, staffPassword);
        await EnsureUserAsync(userManager, "reception@goldencrown.com", "Layla Hassan", "Front Desk Agent", AppRoles.Receptionist, staffPassword);
        await EnsureUserAsync(userManager, "housekeeping@goldencrown.com", "Maria Santos", "Housekeeping Supervisor", AppRoles.Housekeeper, staffPassword);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string jobTitle,
        string role,
        string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
        {
            return;
        }

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            JobTitle = jobTitle,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }

    private static async Task SeedSettingsAsync(HotelDbContext db)
    {
        if (await db.Settings.AnyAsync())
        {
            return;
        }

        var defaults = HotelSettings.Default;
        db.Settings.AddRange(
            new Setting { Key = "Hotel.Name", Value = defaults.Name, Group = "Hotel" },
            new Setting { Key = "Hotel.Tagline", Value = defaults.Tagline, Group = "Hotel" },
            new Setting { Key = "Hotel.Address", Value = defaults.Address, Group = "Hotel" },
            new Setting { Key = "Hotel.Phone", Value = defaults.Phone, Group = "Hotel" },
            new Setting { Key = "Hotel.Email", Value = defaults.Email, Group = "Hotel" },
            new Setting { Key = "Hotel.Website", Value = defaults.Website, Group = "Hotel" },
            new Setting { Key = "Hotel.CurrencySymbol", Value = defaults.CurrencySymbol, Group = "Finance" },
            new Setting { Key = "Hotel.TaxRate", Value = defaults.TaxRate.ToString(System.Globalization.CultureInfo.InvariantCulture), Group = "Finance" },
            new Setting { Key = "Hotel.CheckInTime", Value = defaults.CheckInTime, Group = "Operations" },
            new Setting { Key = "Hotel.CheckOutTime", Value = defaults.CheckOutTime, Group = "Operations" });

        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoDataAsync(HotelDbContext db)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now = DateTime.UtcNow;

        var deluxe = new RoomType
        {
            Name = "Deluxe King",
            Description = "A warm, light-filled room with a plush king bed, marble bathroom and skyline views.",
            BasePrice = 180m, Capacity = 2, BedType = "King bed", SizeSqm = 32,
            Amenities = "Wi-Fi, Smart TV, Minibar, Nespresso, Rain shower, City view",
            ImageUrl = "https://images.unsplash.com/photo-1611892440504-42a792e24d32?auto=format&fit=crop&w=1200&q=80"
        };
        var suite = new RoomType
        {
            Name = "Executive Suite",
            Description = "A separate living room, king bedroom and executive lounge access for longer stays.",
            BasePrice = 320m, Capacity = 3, BedType = "King + sofa bed", SizeSqm = 55,
            Amenities = "Wi-Fi, Lounge access, Bathtub, Workspace, Minibar, Airport transfer",
            ImageUrl = "https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1200&q=80"
        };
        var twin = new RoomType
        {
            Name = "Standard Twin",
            Description = "Comfortable twin room, ideal for colleagues or friends travelling together.",
            BasePrice = 120m, Capacity = 2, BedType = "Two twin beds", SizeSqm = 26,
            Amenities = "Wi-Fi, Smart TV, Tea station, Work desk, Rain shower",
            ImageUrl = "https://images.unsplash.com/photo-1595576508898-0ad5c879a061?auto=format&fit=crop&w=1200&q=80"
        };
        var presidential = new RoomType
        {
            Name = "Presidential Suite",
            Description = "Our signature suite with panoramic terrace, dining room and private butler service.",
            BasePrice = 650m, Capacity = 4, BedType = "King + 2 sofa beds", SizeSqm = 90,
            Amenities = "Butler, Terrace, Dining room, Wi-Fi, Jacuzzi, Private check-in",
            ImageUrl = "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=80"
        };
        var family = new RoomType
        {
            Name = "Family Room",
            Description = "Two connected bedrooms with space for the whole family and a generous lounge.",
            BasePrice = 240m, Capacity = 4, BedType = "King + 2 twin beds", SizeSqm = 42,
            Amenities = "Wi-Fi, Two TVs, Kids welcome pack, Bathtub, Lounge",
            ImageUrl = "https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=1200&q=80"
        };

        db.RoomTypes.AddRange(deluxe, suite, twin, presidential, family);

        var rooms = new List<Room>();
        Room AddRoom(string number, int floor, RoomType type)
        {
            var room = new Room { RoomNumber = number, Floor = floor, RoomType = type, Status = RoomStatus.Available };
            rooms.Add(room);
            return room;
        }

        AddRoom("101", 1, twin);
        AddRoom("102", 1, twin);
        AddRoom("103", 1, twin);
        AddRoom("104", 1, twin);
        AddRoom("105", 1, twin);
        AddRoom("106", 1, twin);

        AddRoom("201", 2, deluxe);
        AddRoom("202", 2, deluxe);
        AddRoom("203", 2, deluxe);
        AddRoom("204", 2, deluxe);
        AddRoom("205", 2, deluxe);
        AddRoom("206", 2, deluxe);
        AddRoom("207", 2, deluxe);
        AddRoom("208", 2, deluxe);

        AddRoom("301", 3, suite);
        AddRoom("302", 3, suite);
        AddRoom("303", 3, suite);
        AddRoom("304", 3, family);
        AddRoom("305", 3, family);
        AddRoom("306", 3, presidential);

        db.Rooms.AddRange(rooms);

        var customers = new[]
        {
            new Customer { FirstName = "Olivia", LastName = "Bennett", Email = "olivia.bennett@example.com", Phone = "+44 7700 900123", Nationality = "British", Country = "United Kingdom", City = "London", IdNumber = "GB-449120" },
            new Customer { FirstName = "Yusuf", LastName = "Ali", Email = "yusuf.ali@example.com", Phone = "+252 61 555 0110", Nationality = "Somali", Country = "Somalia", City = "Mogadishu", IdNumber = "SO-778211" },
            new Customer { FirstName = "Chen", LastName = "Wei", Email = "chen.wei@example.com", Phone = "+86 138 0013 8000", Nationality = "Chinese", Country = "China", City = "Shanghai", IdNumber = "CN-998112" },
            new Customer { FirstName = "Fatima", LastName = "Noor", Email = "fatima.noor@example.com", Phone = "+254 722 445 991", Nationality = "Kenyan", Country = "Kenya", City = "Nairobi", IdNumber = "KE-332815" },
            new Customer { FirstName = "James", LastName = "Okoro", Email = "james.okoro@example.com", Phone = "+234 803 555 1122", Nationality = "Nigerian", Country = "Nigeria", City = "Lagos", IdNumber = "NG-118842" },
            new Customer { FirstName = "Sofia", LastName = "Rossi", Email = "sofia.rossi@example.com", Phone = "+39 333 123 4567", Nationality = "Italian", Country = "Italy", City = "Milan", IdNumber = "IT-553901" },
            new Customer { FirstName = "Ahmed", LastName = "Hersi", Email = "ahmed.hersi@example.com", Phone = "+252 63 444 7788", Nationality = "Somali", Country = "Somalia", City = "Hargeisa", IdNumber = "SO-221904" },
            new Customer { FirstName = "Emily", LastName = "Carter", Email = "emily.carter@example.com", Phone = "+1 415 555 0187", Nationality = "American", Country = "United States", City = "San Francisco", IdNumber = "US-778213" },
            new Customer { FirstName = "Mohamed", LastName = "Abdi", Email = "mohamed.abdi@example.com", Phone = "+252 61 222 3344", Nationality = "Somali", Country = "Somalia", City = "Mogadishu", IdNumber = "SO-889002" },
            new Customer { FirstName = "Priya", LastName = "Sharma", Email = "priya.sharma@example.com", Phone = "+91 98765 43210", Nationality = "Indian", Country = "India", City = "Mumbai", IdNumber = "IN-667112" },
            new Customer { FirstName = "Lucas", LastName = "Meyer", Email = "lucas.meyer@example.com", Phone = "+49 151 2345 6789", Nationality = "German", Country = "Germany", City = "Berlin", IdNumber = "DE-441290" },
            new Customer { FirstName = "Grace", LastName = "Muthoni", Email = "grace.muthoni@example.com", Phone = "+254 733 110 224", Nationality = "Kenyan", Country = "Kenya", City = "Mombasa", IdNumber = "KE-118723" }
        };
        db.Customers.AddRange(customers);

        await db.SaveChangesAsync();

        var roomByNumber = rooms.ToDictionary(r => r.RoomNumber);
        var reservations = new List<Reservation>();

        Reservation Book(
            Customer customer, string roomNumber, DateOnly checkIn, DateOnly checkOut,
            ReservationStatus status, int adults = 2, int children = 0,
            DateTime? actualIn = null, DateTime? actualOut = null, string? notes = null)
        {
            var room = roomByNumber[roomNumber];
            var nights = Math.Max(1, checkOut.DayNumber - checkIn.DayNumber);
            var subtotal = room.RoomType!.BasePrice * nights;
            var tax = Math.Round(subtotal * 0.10m, 2);

            var reservation = new Reservation
            {
                Reference = $"GCH-{checkIn:yyMMdd}-{1000 + reservations.Count + 1}",
                Customer = customer,
                Room = room,
                CheckInDate = checkIn,
                CheckOutDate = checkOut,
                Adults = adults,
                Children = children,
                Status = status,
                RoomRate = room.RoomType.BasePrice,
                TaxAmount = tax,
                TotalAmount = subtotal + tax,
                CreatedAt = checkIn.ToDateTime(new TimeOnly(9, 30)).AddDays(-6),
                CreatedBy = "System",
                Notes = notes,
                ActualCheckIn = actualIn,
                ActualCheckOut = actualOut
            };

            reservations.Add(reservation);
            return reservation;
        }

        // In-house guests
        Book(customers[0], "201", today, today.AddDays(3), ReservationStatus.CheckedIn,
            actualIn: today.ToDateTime(new TimeOnly(14, 12)), notes: "High floor, quiet room requested.");
        Book(customers[1], "205", today.AddDays(-2), today.AddDays(1), ReservationStatus.CheckedIn,
            actualIn: today.AddDays(-2).ToDateTime(new TimeOnly(15, 5)));
        Book(customers[2], "301", today.AddDays(-3), today, ReservationStatus.CheckedIn,
            actualIn: today.AddDays(-3).ToDateTime(new TimeOnly(13, 40)), notes: "Late checkout requested.");

        // Due to depart today
        Book(customers[3], "203", today.AddDays(-2), today.AddDays(1), ReservationStatus.CheckedIn,
            actualIn: today.AddDays(-2).ToDateTime(new TimeOnly(16, 20)));

        // Arrivals today (confirmed)
        Book(customers[4], "103", today, today.AddDays(2), ReservationStatus.Confirmed);
        Book(customers[5], "206", today, today.AddDays(4), ReservationStatus.Confirmed, adults: 1);
        Book(customers[6], "303", today, today.AddDays(1), ReservationStatus.Confirmed);

        // Upcoming
        Book(customers[7], "104", today.AddDays(1), today.AddDays(4), ReservationStatus.Confirmed);
        Book(customers[8], "207", today.AddDays(1), today.AddDays(3), ReservationStatus.Confirmed);
        Book(customers[9], "305", today.AddDays(7), today.AddDays(10), ReservationStatus.Pending, adults: 2, children: 2);
        Book(customers[10], "306", today.AddDays(14), today.AddDays(17), ReservationStatus.Confirmed);

        // Cancelled
        Book(customers[11], "208", today.AddDays(-5), today.AddDays(-2), ReservationStatus.Cancelled);

        // Completed stays / history
        Book(customers[0], "102", today.AddDays(-4), today.AddDays(-1), ReservationStatus.CheckedOut,
            actualIn: today.AddDays(-4).ToDateTime(new TimeOnly(14, 0)),
            actualOut: today.AddDays(-1).ToDateTime(new TimeOnly(10, 45)));

        Book(customers[2], "202", today.AddDays(-10), today.AddDays(-6), ReservationStatus.CheckedOut,
            actualIn: today.AddDays(-10).ToDateTime(new TimeOnly(13, 15)),
            actualOut: today.AddDays(-6).ToDateTime(new TimeOnly(11, 5)));

        var historyRoomTypes = new[] { "204", "302", "304", "106", "101", "203", "306", "105" };
        for (var i = 0; i < historyRoomTypes.Length; i++)
        {
            var monthsAgo = 5 - (i % 6);
            var checkIn = today.AddMonths(-monthsAgo).AddDays(-(i * 2));
            var nights = 2 + (i % 3);
            var customer = customers[(i + 3) % customers.Length];
            Book(customer, historyRoomTypes[i], checkIn, checkIn.AddDays(nights),
                ReservationStatus.CheckedOut,
                actualIn: checkIn.ToDateTime(new TimeOnly(14, 30)),
                actualOut: checkIn.AddDays(nights).ToDateTime(new TimeOnly(10, 30)));
        }

        db.Reservations.AddRange(reservations);
        await db.SaveChangesAsync();

        // Rooms currently in use or blocked
        roomByNumber["201"].Status = RoomStatus.Occupied;
        roomByNumber["205"].Status = RoomStatus.Occupied;
        roomByNumber["301"].Status = RoomStatus.Occupied;
        roomByNumber["203"].Status = RoomStatus.Occupied;
        roomByNumber["106"].Status = RoomStatus.Cleaning;
        roomByNumber["105"].Status = RoomStatus.Maintenance;
        roomByNumber["302"].Status = RoomStatus.OutOfService;
        roomByNumber["105"].Notes = "Air-conditioning unit under repair.";

        // Payments
        var payments = new List<Payment>();
        var paymentIndex = 1;

        foreach (var reservation in reservations)
        {
            if (reservation.Status == ReservationStatus.CheckedOut)
            {
                payments.Add(new Payment
                {
                    PaymentNumber = $"PMT-{DateTime.Today:yyMMdd}-{paymentIndex++:000}",
                    Reservation = reservation,
                    Amount = reservation.TotalAmount,
                    Method = paymentIndex % 3 == 0 ? PaymentMethod.Card : PaymentMethod.Cash,
                    Status = PaymentStatus.Paid,
                    PaidAt = reservation.ActualCheckOut ?? reservation.CheckOutDate.ToDateTime(new TimeOnly(11, 0)),
                    ReceivedBy = "Layla Hassan",
                    Notes = "Settled on departure."
                });
            }
            else if (reservation.Status == ReservationStatus.CheckedIn)
            {
                payments.Add(new Payment
                {
                    PaymentNumber = $"PMT-{DateTime.Today:yyMMdd}-{paymentIndex++:000}",
                    Reservation = reservation,
                    Amount = Math.Round(reservation.TotalAmount * 0.5m, 2),
                    Method = PaymentMethod.Card,
                    Status = PaymentStatus.Paid,
                    PaidAt = reservation.ActualCheckIn,
                    TransactionReference = $"AUTH-{Random.Shared.Next(100000, 999999)}",
                    ReceivedBy = "Layla Hassan",
                    Notes = "50% deposit at check-in."
                });
            }
            else if (reservation.Status == ReservationStatus.Confirmed)
            {
                payments.Add(new Payment
                {
                    PaymentNumber = $"PMT-{DateTime.Today:yyMMdd}-{paymentIndex++:000}",
                    Reservation = reservation,
                    Amount = Math.Round(reservation.TotalAmount * 0.3m, 2),
                    Method = PaymentMethod.Online,
                    Status = PaymentStatus.Paid,
                    PaidAt = reservation.CreatedAt.AddDays(1),
                    TransactionReference = $"WEB-{Random.Shared.Next(100000, 999999)}",
                    ReceivedBy = "Online booking",
                    Notes = "30% booking deposit."
                });
            }
        }

        db.Payments.AddRange(payments);

        // Housekeeping board
        db.HousekeepingTasks.AddRange(
            new HousekeepingTask
            {
                Room = roomByNumber["301"],
                TaskType = HousekeepingTaskType.DepartureClean,
                Priority = HousekeepingPriority.High,
                Status = HousekeepingStatus.Pending,
                AssignedTo = "Maria Santos",
                ScheduledFor = today,
                Notes = "VIP departure — full turndown and amenity refresh."
            },
            new HousekeepingTask
            {
                Room = roomByNumber["204"],
                TaskType = HousekeepingTaskType.StayoverClean,
                Priority = HousekeepingPriority.Normal,
                Status = HousekeepingStatus.InProgress,
                AssignedTo = "Amina Yusuf",
                ScheduledFor = today
            },
            new HousekeepingTask
            {
                Room = roomByNumber["105"],
                TaskType = HousekeepingTaskType.Maintenance,
                Priority = HousekeepingPriority.Urgent,
                Status = HousekeepingStatus.Pending,
                AssignedTo = "John Otieno",
                ScheduledFor = today.AddDays(-1),
                Notes = "A/C not cooling — check refrigerant and filters."
            },
            new HousekeepingTask
            {
                Room = roomByNumber["302"],
                TaskType = HousekeepingTaskType.DeepClean,
                Priority = HousekeepingPriority.Low,
                Status = HousekeepingStatus.Completed,
                AssignedTo = "Maria Santos",
                ScheduledFor = today.AddDays(-2),
                CompletedAt = now.AddDays(-2)
            },
            new HousekeepingTask
            {
                Room = roomByNumber["101"],
                TaskType = HousekeepingTaskType.Inspection,
                Priority = HousekeepingPriority.Normal,
                Status = HousekeepingStatus.Pending,
                AssignedTo = "Maria Santos",
                ScheduledFor = today
            });

        await db.SaveChangesAsync();
    }
}
