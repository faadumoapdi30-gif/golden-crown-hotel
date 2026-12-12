# Golden Crown Hotel

A complete hotel management system built with **ASP.NET Core 10 MVC**, **Entity Framework Core**, **ASP.NET Core Identity**, **Bootstrap 5** and **PostgreSQL (Supabase)**. It is ready to run locally or deploy to **Render** with Docker.

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/faadumoapdi30-gif/golden-crown-hotel)

Source: <https://github.com/faadumoapdi30-gif/golden-crown-hotel>

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-Supabase-3ECF8E)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3)

## Features

| Module | What it does |
| --- | --- |
| **Dashboard** | Occupancy, revenue trend, arrivals/departures, open housekeeping tasks and room-type performance. |
| **Rooms** | Room inventory with status board, retire/restore, quick status changes and filters. |
| **Room types** | Categories, nightly rates, capacity, amenities, images and active state. |
| **Reservations** | Availability-aware booking, edit, cancel, search, date filters and pagination. |
| **Check-in / Check-out** | Front-desk queues, in-house list, automatic room status and departure cleaning tasks. |
| **Customers** | Guest directory with contact details, stay history, lifetime spend and archiving. |
| **Housekeeping** | Task board with priorities, assignments, status workflow and overdue detection. |
| **Payments & billing** | Payment recording, mark paid, refunds, printable invoices and payment history. |
| **Reports** | Revenue, occupancy, ADR, RevPAR, payment mix, room-type revenue, top guests, CSV export. |
| **User management** | Staff accounts, roles, activation/deactivation, password resets and last sign-in. |
| **Settings** | Hotel identity, contact details, currency symbol, tax rate and check-in/out times. |

Additional details:

- Role-based access: **Admin**, **Manager**, **Receptionist**, **Housekeeper**.
- Responsive admin shell with a navy/gold design, mobile sidebar and print styles.
- Public landing page generated from live hotel data.
- Demo data (rooms, guests, reservations, payments, tasks) seeded automatically in development.
- Secure defaults: Identity lockout, anti-forgery tokens, HTTPS redirection and forwarded headers.

## Tech stack

- ASP.NET Core 10 MVC (Razor views)
- Entity Framework Core 10 (Code First + migrations)
- Npgsql provider for PostgreSQL / Supabase
- ASP.NET Core Identity (roles, lockout, password policy)
- Bootstrap 5, custom CSS and vanilla JavaScript
- Docker + Render Blueprint

## Project structure

```
golden crown_hotel/
├─ GoldenCrownHotel/
│  ├─ Controllers/        MVC controllers for every module
│  ├─ Data/               DbContext, connection resolver, seeding
│  ├─ Migrations/         EF Core migrations
│  ├─ Models/             Entities, enums and view models
│  ├─ Services/           Availability, reservations, settings, money, claims
│  ├─ Views/              Razor views and shared layouts
│  └─ wwwroot/            CSS, JS, logo and static assets
├─ Dockerfile
├─ render.yaml
└─ golden crown_hotel.slnx
```

## Run locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Optional: a PostgreSQL database (local or Supabase)

### Quick start (in-memory database)

No database is required for local development. With no connection string and `ASPNETCORE_ENVIRONMENT=Development`, the app uses an in-memory store and seeds demo data on every start.

```bash
cd "golden crown_hotel"
dotnet restore
dotnet run --project GoldenCrownHotel
```

Open <http://localhost:5180>.

> The in-memory database is recreated each run. Data is not persisted between restarts.

### Run against PostgreSQL / Supabase

Set a connection string using any of these options:

```bash
# appsettings.Development.json (ConnectionStrings:DefaultConnection)
# or environment variables:
export ConnectionStrings__DefaultConnection="Host=...;Port=5432;Database=postgres;Username=...;Password=..."
# or a Supabase/Render style URL:
export SUPABASE_CONNECTION_STRING="postgresql://postgres.<ref>:<password>@aws-0-<region>.pooler.supabase.com:5432/postgres"
# or:
export DATABASE_URL="postgresql://..."
```

Then run the app. On startup it applies pending migrations (`Database.MigrateAsync`) and seeds roles, the first admin, settings and demo content when the database is empty.

For manual migration commands:

```bash
dotnet ef database update --project GoldenCrownHotel --startup-project GoldenCrownHotel
```

## Demo accounts

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@goldencrown.com` | `Admin@12345` |
| Manager | `manager@goldencrown.com` | `Staff@12345` |
| Receptionist | `reception@goldencrown.com` | `Staff@12345` |
| Housekeeper | `housekeeping@goldencrown.com` | `Staff@12345` |

Change these immediately for any real deployment. The seeding values can be overridden with:

```
Seed__AdminEmail
Seed__AdminPassword
Seed__StaffPassword
```

## Supabase setup

1. Create a project at [supabase.com](https://supabase.com).
2. Go to **Project settings → Database** and copy the **Session pooler** connection string.
3. Prefer the `postgresql://...` URI form; the app converts it to an Npgsql connection string and handles Supabase pooler requirements.
4. Add the URI as `SUPABASE_CONNECTION_STRING` (Render) or `ConnectionStrings:DefaultConnection` (local).
5. Start the app once so EF Core applies the included migrations.

If your network requires IPv4, use the **Session pooler** host (`...pooler.supabase.com`). The transaction pooler also works because the resolver disables prepared statements for pooler hosts.

## Deploy to Render

The repository includes a `Dockerfile` and a `render.yaml` blueprint.

**One-click:** <https://render.com/deploy?repo=https://github.com/faadumoapdi30-gif/golden-crown-hotel>

Render will ask for `SUPABASE_CONNECTION_STRING`, `Seed__AdminPassword` and
`Seed__StaffPassword` while creating the service. Paste the Supabase Session
pooler URI and choose strong passwords.

### Option A - Blueprint

1. Push this project to GitHub.
2. In Render, choose **New → Blueprint** and select the repository.
3. Render reads `render.yaml` and creates the `golden-crown-hotel` web service.
4. Set the secret environment variables when prompted:
   - `SUPABASE_CONNECTION_STRING`
   - `Seed__AdminPassword`
   - `Seed__StaffPassword`
5. Deploy. The health check is `GET /health`.

### Option B — Manual Docker service

- **Runtime:** Docker
- **Dockerfile path:** `./Dockerfile`
- **Health check path:** `/health`
- **Environment:**
  - `ASPNETCORE_ENVIRONMENT=Production`
  - `SUPABASE_CONNECTION_STRING=<your Supabase URI>`
  - `Seed__DemoData=true` (first deploy only, optional)

The container entrypoint binds Kestrel to Render's `$PORT` on `0.0.0.0`.

### Build the image locally

```bash
cd "golden crown_hotel"
docker build -t golden-crown-hotel .
docker run --rm -p 8080:8080 \
  -e SUPABASE_CONNECTION_STRING="postgresql://..." \
  golden-crown-hotel
```

## Environment variables reference

| Variable | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | Standard .NET connection string. |
| `SUPABASE_CONNECTION_STRING` | Supabase `postgresql://` URI (also accepts an Npgsql string). |
| `DATABASE_URL` | Fallback Render/Supabase style URL. |
| `Database__UseInMemory` | Force the in-memory provider (`true`/`false`). |
| `Seed__DemoData` | Seed demo hotel content on an empty database. |
| `Seed__AdminEmail` / `Seed__AdminPassword` | First administrator account. |
| `Seed__StaffPassword` | Password for seeded staff accounts. |
| `ASPNETCORE_ENVIRONMENT` | `Development` or `Production`. |
| `PORT` | Injected by Render; used by the Docker entrypoint. |

## Database migrations

```bash
# Create a new migration
dotnet ef migrations add <Name> --project GoldenCrownHotel --startup-project GoldenCrownHotel

# Apply migrations
dotnet ef database update --project GoldenCrownHotel --startup-project GoldenCrownHotel

# Remove the last migration
dotnet ef migrations remove --project GoldenCrownHotel --startup-project GoldenCrownHotel
```

If you run EF commands in Development without a connection string, supply a placeholder PostgreSQL connection string so the design-time host selects Npgsql instead of the in-memory provider:

```bash
ConnectionStrings__DefaultConnection="Host=localhost;Database=goldencrown;Username=postgres;Password=postgres" \
dotnet ef migrations add MyMigration --project GoldenCrownHotel --startup-project GoldenCrownHotel
```

## Security notes

- Change the seeded passwords and use strong secrets in production.
- The app fails fast in Production when no database is configured.
- Use HTTPS; forwarded headers are enabled for reverse proxies such as Render.
- In-memory mode is intended for development and demos only.
