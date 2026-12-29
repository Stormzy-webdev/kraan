using Kraan.Api.Storage;

namespace Kraan.Api.Endpoints;

public record OutageDto(long StartedAt, long? EndedAt, long DurationMs, int ReportCount, string? EndedBy);

public record HistoryDto(string SuburbId, int Year, int OutageCount, long TotalMs, List<OutageDto> Outages);

public static class SuburbEndpoints
{
    public static void MapSuburbEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/suburbs", async (ReportCache cache) => Results.Ok((await cache.GetAsync()).Suburbs));
        app.MapGet("/api/suburbs/{id}/history", GetHistory);
    }

    private static async Task<IResult> GetHistory(string id, ReportCache cache, TimeProvider clock)
    {
        var snapshot = await cache.GetAsync();
        if (!snapshot.Suburbs.Any(s => s.Id == id))
            return ApiError.Result(404, "unknown_suburb", "Pick a suburb from the list.");

        var history = OutageHistory.ForYear(snapshot.Reports.Where(r => r.SuburbId == id), clock.GetUtcNow());
        var outages = history.Outages.Select(o => new OutageDto(
            o.StartedAt.ToUnixTimeMilliseconds(),
            o.EndedAt?.ToUnixTimeMilliseconds(),
            (long)o.Duration.TotalMilliseconds,
            o.ReportCount,
            o.EndedBy)).ToList();

        return Results.Ok(new HistoryDto(id, history.Year, history.OutageCount, (long)history.Total.TotalMilliseconds, outages));
    }
}
