using Azure.Monitor.OpenTelemetry.AspNetCore;
using Kraan.Api;
using Kraan.Api.Data;
using Kraan.Api.Endpoints;
using Kraan.Api.Storage;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// The database is not migrated at startup: the deploy does that as its own step.
builder.Services.AddDbContextFactory<KraanDb>(options =>
    options.UseSqlServer(config.GetConnectionString("Kraan"), KraanDb.ConfigureSql));
builder.Services.AddSingleton<IReportStore, SqlReportStore>();
builder.Services.AddSingleton<ReportCache>(); // one for the whole app: it is the in-memory copy
builder.Services.AddSingleton(TimeProvider.System); // tests swap in a fake clock

// Throw on a bad request body, so our error handler can answer in the usual JSON shape.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddKraanRateLimits();

// Only these websites may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(config.GetSection("AllowedOrigins").Get<string[]>() ?? [])
    .WithHeaders("content-type", DeviceId.Header.ToLowerInvariant())
    .WithMethods("GET", "POST")
    .WithExposedHeaders("Date") // lets the frontend correct for a wrong phone clock
    .SetPreflightMaxAge(TimeSpan.FromHours(1))));

// Azure sets WEBSITE_SITE_NAME on App Service. There, every request arrives through Azure's
// front end, which appends the real caller's IP to X-Forwarded-For. Trust only that last entry.
// Anywhere else the header could be typed by anyone, so it is ignored.
var onAppService = !string.IsNullOrEmpty(config["WEBSITE_SITE_NAME"]);
if (onAppService)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
        options.ForwardLimit = 1;
        options.KnownProxies.Clear(); // Azure's front end has no fixed address to list here
        options.KnownIPNetworks.Clear();
    });
}

// Monitoring is only switched on where Azure provides the connection string.
if (!string.IsNullOrEmpty(config["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
    builder.Services.AddOpenTelemetry().UseAzureMonitor();

var app = builder.Build();

// Order matters: real IP first, then CORS so that error and "too many" responses carry its headers.
if (onAppService) app.UseForwardedHeaders();
app.UseCors();
app.Use(ApiError.HandleExceptions);
app.UseRateLimiter();

// For Azure's health check. It must not touch the database, or it would never get to sleep.
app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
app.MapSuburbEndpoints();
app.MapReportEndpoints();

app.Run();
