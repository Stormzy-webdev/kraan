using Kraan.Api.Data;
using Kraan.Api.Storage;
using Microsoft.AspNetCore.Mvc;

namespace Kraan.Api.Endpoints;

public record ReportRequest(string? SuburbId, string? Status);

// Same shape as the frontend's reports. DeviceId is only filled in on the caller's own.
public record ReportDto(Guid Id, string SuburbId, string Status, long At, string? DeviceId)
{
    public static ReportDto From(Report r, DeviceId? caller) =>
        new(r.Id, r.SuburbId, r.Status, r.At.ToUnixTimeMilliseconds(),
            caller is not null && caller.Hash == r.DeviceHash ? caller.Value : null);
}

public static class ReportEndpoints
{
    private static readonly TimeSpan DefaultWindow = TimeSpan.FromDays(30);

    public static void MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reports", GetReports);
        app.MapPost("/api/reports", PostReport)
            .RequireRateLimiting(RateLimits.Posts)
            .WithMetadata(new RequestSizeLimitAttribute(1024)); // a real report is under 100 bytes
    }

    private static async Task<IResult> GetReports(string? since, HttpContext context, ReportCache cache, TimeProvider clock)
    {
        // Parsed by hand so a bad value gets our own error message.
        long sinceMs = 0;
        if (since is not null && (!long.TryParse(since, out sinceMs) || sinceMs < 0 || sinceMs > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds()))
            return ApiError.Result(400, "bad_since", "since must be a time in milliseconds.");

        var all = (await cache.GetAsync()).Reports;
        var now = clock.GetUtcNow();

        IEnumerable<Report> wanted;
        if (since is not null)
        {
            var from = DateTimeOffset.FromUnixTimeMilliseconds(sinceMs);
            wanted = all.Where(r => r.At >= from);
        }
        else
        {
            // The last 30 days, plus all of any outage on the map now that started before that,
            // so the frontend can tell how long the taps have been dry.
            var from = now - DefaultWindow;
            var onTheMap = all.GroupBy(r => r.SuburbId)
                .SelectMany(suburb => OutageHistory.OnTheMap(suburb.ToList(), now))
                .Select(r => r.Id)
                .ToHashSet();
            wanted = all.Where(r => r.At >= from || onTheMap.Contains(r.Id));
        }

        // The answer differs per device, so nothing in between may cache it.
        context.Response.Headers.CacheControl = "no-store";
        var caller = DeviceId.From(context.Request);
        return Results.Ok(wanted.Select(r => ReportDto.From(r, caller)).ToList());
    }

    private static async Task<IResult> PostReport(ReportRequest body, HttpContext context, ReportCache cache)
    {
        var caller = DeviceId.From(context.Request);
        if (caller is null)
            return ApiError.Result(400, "missing_device", "Reload the page and try again.");
        if (!ReportStatus.IsValid(body.Status))
            return ApiError.Result(400, "unknown_status", "status must be no_water, low_pressure or restored.");
        if (!(await cache.GetAsync()).Suburbs.Any(s => s.Id == body.SuburbId))
            return ApiError.Result(404, "unknown_suburb", "Pick a suburb from the list.");

        var result = await cache.AddAsync(body.SuburbId!, body.Status!, caller.Hash);
        if (result.Report is null)
        {
            context.Response.Headers.RetryAfter = Math.Ceiling(result.Wait.TotalSeconds).ToString("0");
            return Results.Json(
                new ApiError("cooldown", "You reported this suburb recently. Wait before reporting it again.",
                    (long)result.Wait.TotalMilliseconds),
                statusCode: 429);
        }
        return Results.Json(ReportDto.From(result.Report, caller), statusCode: 201);
    }
}
