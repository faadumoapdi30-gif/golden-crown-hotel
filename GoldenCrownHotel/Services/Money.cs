namespace GoldenCrownHotel.Services;

/// <summary>
/// Formats money for the whole application. The symbol is refreshed from the
/// Settings module whenever hotel settings are loaded or updated.
/// </summary>
public static class Money
{
    public static string Symbol { get; set; } = "$";

    public static string Format(decimal value, int decimals = 2) =>
        $"{Symbol}{value.ToString(decimals == 0 ? "N0" : "N" + decimals)}";

    public static string ToMoney(this decimal value) => Format(value);

    public static string ToMoney(this decimal value, int decimals) => Format(value, decimals);
}
