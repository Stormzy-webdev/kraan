using System.Data.Common;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore.Storage;

namespace Kraan.Api.Endpoints;

// Every error the API sends looks like { "error": "code", "message": "what to do" }.
public record ApiError(
    string Error,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? WaitMs = null)
{
    public static IResult Result(int status, string error, string message) =>
        Results.Json(new ApiError(error, message), statusCode: status);

    // Turns any unhandled exception into JSON, without leaking details to the caller.
    // It runs after the CORS step, so the browser can still read these responses.
    public static async Task HandleExceptions(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            var logger = context.RequestServices.GetRequiredService<ILogger<ApiError>>();
            IResult result;
            if (error is BadHttpRequestException bad) // broken JSON, body too big, wrong content type
            {
                result = Result(bad.StatusCode, "bad_request", "Send a small JSON body with suburbId and status.");
            }
            else if (IsDatabaseProblem(error))
            {
                logger.LogError(error, "Database unavailable");
                result = Result(503, "unavailable", "Kraan is waking up. Try again in a minute.");
            }
            else
            {
                logger.LogError(error, "Unhandled error");
                result = Result(500, "server_error", "Something went wrong. Try again.");
            }
            await result.ExecuteAsync(context);
        }
    }

    // EF wraps database errors in other exceptions, so look all the way down.
    private static bool IsDatabaseProblem(Exception? error)
    {
        for (; error is not null; error = error.InnerException)
            if (error is DbException or RetryLimitExceededException or TimeoutException) return true;
        return false;
    }
}
