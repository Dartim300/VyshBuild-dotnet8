using Microsoft.AspNetCore.Http.Features;
using VyshBuild.Contracts;
using VyshBuild.Gateway;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = Limits.FileBytes + 65536);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = Limits.FileBytes + 65536);
foreach (var name in new[] { "Store", "Analyze" })
{
    builder.Services.AddHttpClient(name, c =>
    {
        c.BaseAddress = new Uri(builder.Configuration[name.ToUpperInvariant() + "_URL"]
            ?? $"http://{name.ToLowerInvariant()}:8080");
        c.Timeout = TimeSpan.FromSeconds(name == "Store" ? 5 : 12);
    });
}
builder.Services.AddSingleton<Backend>();
builder.Services.AddSingleton(new LocalRecords<Submission>(builder.Configuration["DATA_DIR"] ?? "data/gateway"));
var app = builder.Build();
app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (BackendError error)
    { await Results.Problem(error.Message, statusCode: error.Status).ExecuteAsync(context); }
    catch (BadHttpRequestException error)
    { await Results.Problem(error.Message, statusCode: error.StatusCode).ExecuteAsync(context); }
    catch (InvalidDataException)
    { await Results.Problem("Некорректная multipart-форма", statusCode: 400).ExecuteAsync(context); }
});
app.MapGet("/health", () => Results.Ok());
app.MapPost("/submissions", async (HttpRequest request, LocalRecords<Submission> records,
    Backend backend, CancellationToken ct) =>
{
    if (!request.HasFormContentType) return Results.Problem("Ожидается multipart/form-data", statusCode: 415);
    var form = await request.ReadFormAsync(ct);
    var student = form["student"].ToString().Trim();
    var assignment = form["assignment"].ToString().Trim();
    var file = form.Files.GetFile("file");
    if (student.Length is 0 or > 120 || assignment.Length is 0 or > 120 || assignment.Contains('/') || file is null)
        return Results.Problem("Укажите student, assignment (до 120 символов) и file. В задании недопустим /.", statusCode: 400);
    if (file.Length > Limits.FileBytes) return Results.Problem("Файл больше 8 МиБ", statusCode: 413);
    var filename = Path.GetFileName(file.FileName.Replace('\\', '/'));
    if (string.IsNullOrWhiteSpace(filename)) return Results.Problem("Отсутствует имя файла", statusCode: 400);
    var artifact = await backend.Send<Artifact>("Store", HttpMethod.Post, "/artifacts",
        new StreamContent(file.OpenReadStream()), ct);
    var sub = new Submission(Guid.NewGuid(), artifact.Id, student, assignment, filename, DateTimeOffset.UtcNow);
    records.Add(sub.Id, sub);
    return await backend.Analyze(sub, true, ct);
});
app.MapPost("/submissions/{id:guid}/retry", async (Guid id, LocalRecords<Submission> records, Backend backend,
    CancellationToken ct) => records.Find(id) is { } sub
    ? await backend.Analyze(sub, false, ct) : Results.NotFound());
app.MapGet("/reports/{id:guid}", (Guid id, Backend backend, CancellationToken ct) =>
    backend.Send<Report>("Analyze", HttpMethod.Get, $"/reports/{id}", null, ct));
app.MapGet("/reports/{id:guid}/card", async (Guid id, Backend backend, CancellationToken ct) =>
    Results.Content(Card.Render(await backend.Send<Report>("Analyze", HttpMethod.Get, $"/reports/{id}", null, ct)),
        "text/html; charset=utf-8"));
app.MapGet("/assignments/{assignment}/reports", async (string assignment, LocalRecords<Submission> records,
    Backend backend, CancellationToken ct) =>
{
    var submissions = records.All().Where(s => s.Assignment == assignment).OrderBy(s => s.SubmittedAt).ToList();
    var reports = await backend.Send<List<Report>>("Analyze", HttpMethod.Get,
        "/reports?assignment=" + Uri.EscapeDataString(assignment), null, ct);
    var byId = reports.ToDictionary(r => r.Submission.Id);
    var items = submissions.Select(sub => byId.TryGetValue(sub.Id, out var report)
        ? new Attempt(sub, report.Success ? "passed" : "failed", report.Success)
        : new Attempt(sub, "pending", null)).ToList();
    return new Summary(assignment, items.Count, items.Count(i => i.Success == true),
        items.Count(i => i.Success == false), items.Count(i => i.Success is null), items);
});
app.Run();
