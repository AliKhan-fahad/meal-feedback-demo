using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var feedback = new ConcurrentDictionary<Guid, Feedback>();
var validStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { "New", "InReview", "Resolved" };

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/feedback", () => Results.Ok(feedback.Values.OrderByDescending(x => x.CreatedAt)));

app.MapPost("/api/feedback", (CreateFeedback request) =>
{
    if (string.IsNullOrWhiteSpace(request.Category) || string.IsNullOrWhiteSpace(request.Summary))
        return Results.BadRequest(new { error = "Category and summary are required." });
    var item = new Feedback(Guid.NewGuid(), request.Category.Trim(), request.Summary.Trim(),
        "New", DateTimeOffset.UtcNow, null);
    feedback[item.Id] = item;
    return Results.Created($"/api/feedback/{item.Id}", item);
});

app.MapPatch("/api/feedback/{id:guid}/status", (Guid id, ChangeStatus request) =>
{
    if (!feedback.TryGetValue(id, out var item))
        return Results.NotFound();
    if (!validStatuses.Contains(request.Status ?? ""))
        return Results.BadRequest(new { error = "Status must be New, InReview, or Resolved." });
    var status = validStatuses.First(x => x.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
    var updated = item with { Status = status, ResolvedAt = status == "Resolved" ? DateTimeOffset.UtcNow : null };
    feedback[id] = updated;
    return Results.Ok(updated);
});

app.MapGet("/api/dashboard", (DateTimeOffset? from, DateTimeOffset? to) =>
{
    if (from > to) return Results.BadRequest(new { error = "'from' must not be after 'to'." });
    var selected = feedback.Values.Where(x =>
        (!from.HasValue || x.CreatedAt >= from) && (!to.HasValue || x.CreatedAt <= to)).ToArray();
    return Results.Ok(new
    {
        total = selected.Length,
        byStatus = selected.GroupBy(x => x.Status).ToDictionary(x => x.Key, x => x.Count()),
        byCategory = selected.GroupBy(x => x.Category).ToDictionary(x => x.Key, x => x.Count()),
        unresolved = selected.Count(x => x.Status != "Resolved")
    });
});

app.Run();

record CreateFeedback(string Category, string Summary);
record ChangeStatus(string? Status);
record Feedback(Guid Id, string Category, string Summary, string Status,
    DateTimeOffset CreatedAt, DateTimeOffset? ResolvedAt);
