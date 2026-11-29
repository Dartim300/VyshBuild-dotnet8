using VyshBuild.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = Limits.FileBytes);
var app = builder.Build();
var data = Directory.CreateDirectory(builder.Configuration["DATA_DIR"] ?? "data/store").FullName;

app.MapGet("/health", () => Results.Ok());
app.MapPost("/artifacts", async (HttpRequest request, CancellationToken ct) =>
{
    var id = Guid.NewGuid();
    var path = Path.Combine(data, id.ToString("N"));
    var temporary = path + ".tmp";
    try
    {
        await using (var output = File.Create(temporary))
            await request.Body.CopyToAsync(output, ct);
        File.Move(temporary, path);
        return Results.Created($"/artifacts/{id}", new Artifact(id));
    }
    finally { File.Delete(temporary); }
});
app.MapGet("/artifacts/{id:guid}", (Guid id) =>
{
    var path = Path.Combine(data, id.ToString("N"));
    return File.Exists(path) ? Results.File(path, "application/octet-stream") : Results.NotFound();
});
app.Run();
