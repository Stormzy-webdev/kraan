using System.Net.Http.Json;
using System.Text.Json;

namespace Kraan.Api.Tests;

// Small helpers so the tests read like what a browser does.
public static class Http
{
    public static Task<HttpResponseMessage> Send(this HttpClient client, HttpMethod method, string url,
        string? device = null, object? body = null, params (string Name, string Value)[] headers)
    {
        var request = new HttpRequestMessage(method, url);
        if (device is not null) request.Headers.Add("X-Device-Id", device);
        foreach (var (name, value) in headers) request.Headers.Add(name, value);
        if (body is string raw) request.Content = new StringContent(raw, System.Text.Encoding.UTF8, "application/json");
        else if (body is not null) request.Content = JsonContent.Create(body);
        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> Report(this HttpClient client, string device,
        string suburbId = "melville", string status = "no_water", params (string, string)[] headers) =>
        client.Send(HttpMethod.Post, "/api/reports", device, new { suburbId, status }, headers);

    public static async Task<JsonElement> Json(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public static string NewDevice() => Guid.NewGuid().ToString();
}
