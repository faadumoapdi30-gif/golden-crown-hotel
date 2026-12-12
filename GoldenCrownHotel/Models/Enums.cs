namespace GoldenCrownHotel.Models;

public enum RoomStatus
{
    Available = 0,
    Occupied = 1,
    Cleaning = 2,
    Maintenance = 3,
    OutOfService = 4
}

public enum ReservationStatus
{
    Pending = 0,
    Confirmed = 1,
    CheckedIn = 2,
    CheckedOut = 3,
    Cancelled = 4,
    NoShow = 5
}

public enum PaymentMethod
{
    Cash = 0,
    Card = 1,
    BankTransfer = 2,
    Online = 3
}

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Refunded = 2,
    Failed = 3
}

public enum HousekeepingTaskType
{
    DepartureClean = 0,
    StayoverClean = 1,
    DeepClean = 2,
    Maintenance = 3,
    Inspection = 4
}

public enum HousekeepingPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}

public enum HousekeepingStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Inspected = 3
}

public static class StatusExtensions
{
    public static string Label(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "Pending",
        ReservationStatus.Confirmed => "Confirmed",
        ReservationStatus.CheckedIn => "Checked in",
        ReservationStatus.CheckedOut => "Checked out",
        ReservationStatus.Cancelled => "Cancelled",
        ReservationStatus.NoShow => "No show",
        _ => status.ToString()
    };

    public static string BadgeClass(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "pill-gold",
        ReservationStatus.Confirmed => "pill-blue",
        ReservationStatus.CheckedIn => "pill-green",
        ReservationStatus.CheckedOut => "pill-grey",
        ReservationStatus.Cancelled => "pill-red",
        ReservationStatus.NoShow => "pill-navy",
        _ => "pill-grey"
    };

    public static string Label(this RoomStatus status) => status switch
    {
        RoomStatus.Available => "Available",
        RoomStatus.Occupied => "Occupied",
        RoomStatus.Cleaning => "Cleaning",
        RoomStatus.Maintenance => "Maintenance",
        RoomStatus.OutOfService => "Out of service",
        _ => status.ToString()
    };

    public static string BadgeClass(this RoomStatus status) => status switch
    {
        RoomStatus.Available => "pill-green",
        RoomStatus.Occupied => "pill-blue",
        RoomStatus.Cleaning => "pill-gold",
        RoomStatus.Maintenance => "pill-grey",
        RoomStatus.OutOfService => "pill-red",
        _ => "pill-grey"
    };

    public static string BadgeClass(this PaymentStatus status) => status switch
    {
        PaymentStatus.Paid => "pill-green",
        PaymentStatus.Pending => "pill-gold",
        PaymentStatus.Refunded => "pill-blue",
        PaymentStatus.Failed => "pill-red",
        _ => "pill-grey"
    };

    public static string BadgeClass(this HousekeepingStatus status) => status switch
    {
        HousekeepingStatus.Pending => "pill-gold",
        HousekeepingStatus.InProgress => "pill-blue",
        HousekeepingStatus.Completed => "pill-green",
        HousekeepingStatus.Inspected => "pill-navy",
        _ => "pill-grey"
    };

    public static string BadgeClass(this HousekeepingPriority priority) => priority switch
    {
        HousekeepingPriority.Low => "pill-grey",
        HousekeepingPriority.Normal => "pill-blue",
        HousekeepingPriority.High => "pill-gold",
        HousekeepingPriority.Urgent => "pill-red",
        _ => "pill-grey"
    };

    public static string Label(this HousekeepingTaskType type) => type switch
    {
        HousekeepingTaskType.DepartureClean => "Departure clean",
        HousekeepingTaskType.StayoverClean => "Stayover clean",
        HousekeepingTaskType.DeepClean => "Deep clean",
        HousekeepingTaskType.Maintenance => "Maintenance",
        HousekeepingTaskType.Inspection => "Inspection",
        _ => type.ToString()
    };

    public static string Label(this PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Cash",
        PaymentMethod.Card => "Card",
        PaymentMethod.BankTransfer => "Bank transfer",
        PaymentMethod.Online => "Online",
        _ => method.ToString()
    };

    public static string Label(this PaymentStatus status) => status switch
    {
        PaymentStatus.Paid => "Paid",
        PaymentStatus.Pending => "Pending",
        PaymentStatus.Refunded => "Refunded",
        PaymentStatus.Failed => "Failed",
        _ => status.ToString()
    };

    public static string Label(this HousekeepingStatus status) => status switch
    {
        HousekeepingStatus.Pending => "Pending",
        HousekeepingStatus.InProgress => "In progress",
        HousekeepingStatus.Completed => "Completed",
        HousekeepingStatus.Inspected => "Inspected",
        _ => status.ToString()
    };

    public static string Label(this HousekeepingPriority priority) => priority switch
    {
        HousekeepingPriority.Low => "Low",
        HousekeepingPriority.Normal => "Normal",
        HousekeepingPriority.High => "High",
        HousekeepingPriority.Urgent => "Urgent",
        _ => priority.ToString()
    };

    public static string TextClass(this ReservationStatus status) => status switch
    {
        ReservationStatus.Cancelled => "is-red",
        ReservationStatus.NoShow => "is-red",
        ReservationStatus.Pending => "is-gold",
        _ => ""
    };
}
