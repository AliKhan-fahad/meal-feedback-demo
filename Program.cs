using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using QualityCompliance;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var app = builder.Build();
var findings = new ConcurrentDictionary<Guid, Finding>();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/findings", () => Results.Ok(findings.Values.Select(Snapshot)
    .OrderByDescending(x => x.CreatedAt)));
app.MapGet("/api/findings/{id:guid}", (Guid id) =>
    findings.TryGetValue(id, out var finding) ? Results.Ok(Snapshot(finding)) : Results.NotFound());

app.MapPost("/api/findings", (CreateFinding request) =>
{
    try
    {
        var finding = Finding.Create(request);
        findings[finding.Id] = finding;
        return Results.Created($"/api/findings/{finding.Id}", Snapshot(finding));
    }
    catch (ComplianceException error) { return Results.BadRequest(new { error = error.Message }); }
});

app.MapPost("/api/findings/{id:guid}/actions", (Guid id, FindingAction request) =>
{
    if (!findings.TryGetValue(id, out var finding)) return Results.NotFound();
    try
    {
        lock (finding)
        {
            finding.Apply(request);
            return Results.Ok(finding.Snapshot());
        }
    }
    catch (ComplianceException error) { return Results.Conflict(new { error = error.Message }); }
});

app.MapGet("/api/dashboard", (DateTimeOffset? from, DateTimeOffset? to, string? category) =>
{
    if (from > to) return Results.BadRequest(new { error = "from must not exceed to." });
    var selected = findings.Values.Select(Snapshot).Where(x =>
        (!from.HasValue || x.CreatedAt >= from) &&
        (!to.HasValue || x.CreatedAt <= to) &&
        (string.IsNullOrWhiteSpace(category) || x.Category.Equals(category, StringComparison.OrdinalIgnoreCase))).ToArray();
    var now = DateTimeOffset.UtcNow;
    return Results.Ok(new
    {
        total = selected.Length,
        byStatus = selected.GroupBy(x => x.Status).ToDictionary(x => x.Key.ToString(), x => x.Count()),
        bySeverity = selected.GroupBy(x => x.Severity).ToDictionary(x => x.Key.ToString(), x => x.Count()),
        overdue = selected.Count(x => x.Status != FindingStatus.Closed && x.DueAt < now)
    });
});

app.Run();

static FindingSnapshot Snapshot(Finding finding)
{
    lock (finding) return finding.Snapshot();
}
