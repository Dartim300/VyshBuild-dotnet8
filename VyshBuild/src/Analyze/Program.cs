using VyshBuild.Analysis;
using VyshBuild.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("store", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["STORE_URL"] ?? "http://store:8080");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton(new LocalRecords<Report>(builder.Configuration["DATA_DIR"] ?? "data/analyze"));
var app = builder.Build();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/reports/{id:guid}", (Guid id, LocalRecords<Report> reports) =>
    reports.Find(id) is { } report ? Results.Ok(report) : Results.NotFound());
app.MapGet("/reports", (string assignment, LocalRecords<Report> reports) =>
    reports.All().Where(r => r.Submission.Assignment == assignment).ToList());
app.MapPut("/reports/{id:guid}", async (Guid id, Submission sub, LocalRecords<Report> reports,
    IHttpClientFactory clients, CancellationToken ct) =>
{
    if (id != sub.Id) return Results.BadRequest();
    if (reports.Find(id) is { } existing) return Results.Ok(existing);
    try
    {
        using var store = clients.CreateClient("store");
        using var response = await store.GetAsync($"/artifacts/{sub.ArtifactId}", ct);
        if (!response.IsSuccessStatusCode)
            return Results.Problem($"Store не вернул артефакт: HTTP {(int)response.StatusCode}", statusCode: 502);
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var checks = BuildRules.Inspect(sub.FileName, bytes);
        return Results.Ok(reports.Add(id, new Report(sub, DateTimeOffset.UtcNow, checks.All(c => c.Passed), checks)));
    }
    catch (HttpRequestException) { return Results.Problem("Store недоступен", statusCode: 503); }
    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
    { return Results.Problem("Store не ответил вовремя", statusCode: 504); }
});
app.Run();
