using Npgsql;

namespace GoldenCrownHotel.Data;

/// <summary>
/// Resolves a PostgreSQL connection string from configuration, Render-style
/// environment variables, or a Supabase style postgres:// URL.
/// </summary>
public static class ConnectionStringResolver
{
    public static string? Resolve(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = Environment.GetEnvironmentVariable("SUPABASE_CONNECTION_STRING");
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = configuration["SUPABASE_CONNECTION_STRING"] ?? configuration["DATABASE_URL"];
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        // Npgsql cannot consume a URI directly, so translate postgres://user:pass@host/db
        if (!Uri.TryCreate(connectionString, UriKind.Absolute, out var uri)
            || (uri.Scheme != "postgres" && uri.Scheme != "postgresql"))
        {
            return connectionString;
        }

        var userInfo = uri.UserInfo.Split(':', 2);
        if (userInfo.Length != 2 || string.IsNullOrWhiteSpace(uri.AbsolutePath))
        {
            throw new InvalidOperationException(
                "The database URL must include a username, password and database name.");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = Uri.UnescapeDataString(userInfo[1]),
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            SslMode = SslMode.Require
        };

        // Supabase transaction pooler requires this for prepared statements.
        if (uri.Host.Contains("-pooler", StringComparison.OrdinalIgnoreCase))
        {
            builder.MaxAutoPrepare = 0;
            builder.NoResetOnClose = true;
        }

        return builder.ConnectionString;
    }
}
