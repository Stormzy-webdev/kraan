namespace Kraan.Api.Data;

public class Suburb
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string City { get; init; } // "jhb" or "cpt", same as the frontend
    public double Lat { get; init; }
    public double Lng { get; init; }
}

public class Report
{
    public Guid Id { get; init; }
    public required string SuburbId { get; init; }
    public required string Status { get; init; } // one of ReportStatus
    public DateTimeOffset At { get; init; }

    // SHA-256 of the device ID. We never store the ID itself, an IP or anything personal.
    public required string DeviceHash { get; init; }
}

public static class ReportStatus
{
    public const string NoWater = "no_water";
    public const string LowPressure = "low_pressure";
    public const string Restored = "restored";

    public static bool IsValid(string? status) => status is NoWater or LowPressure or Restored;
}
