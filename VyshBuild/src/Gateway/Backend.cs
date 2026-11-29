using System.Net.Http.Json;
using System.Text.Json;
using VyshBuild.Contracts;

namespace VyshBuild.Gateway;

public sealed class BackendError(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public sealed class Backend(IHttpClientFactory factory)
{
    public async Task<T> Send<T>(string service, HttpMethod method, string path, HttpContent? content,
        CancellationToken ct) where T : class
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        using var client = factory.CreateClient(service);
        try
        {
            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                var message = $"{service}: HTTP {status}";
                if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
                {
                    using var details = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                    if (details.RootElement.TryGetProperty("detail", out var detail)) message += $" — {detail}";
                }
                throw new BackendError(status >= 500 && status is not (503 or 504) ? 502 : status, message);
            }
            return await response.Content.ReadFromJsonAsync<T>(ct)
                ?? throw new BackendError(502, $"{service}: пустой ответ");
        }
        catch (HttpRequestException) { throw new BackendError(503, $"{service}: сервис недоступен"); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { throw new BackendError(504, $"{service}: превышено время ожидания"); }
        catch (JsonException) { throw new BackendError(502, $"{service}: некорректный ответ"); }
    }

    public async Task<IResult> Analyze(Submission sub, bool created, CancellationToken ct)
    {
        try
        {
            var path = $"/reports/{sub.Id}";
            var report = await Send<Report>("Analyze", HttpMethod.Put, path, JsonContent.Create(sub), ct);
            return created ? Results.Created(path, report) : Results.Ok(report);
        }
        catch (BackendError error)
        {
            return Results.Problem(error.Message, statusCode: error.Status,
                title: "Сдача сохранена, проверку можно повторить",
                extensions: new Dictionary<string, object?> {
                    ["submissionId"] = sub.Id, ["retry"] = $"/submissions/{sub.Id}/retry" });
        }
    }
}
