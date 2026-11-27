using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PersonaUX.Api.Data;
using PersonaUX.Api.Models;
using PersonaUX.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddDbContext<PersonaUxDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("PersonaUx") ?? "Data Source=personaux.db"));
builder.Services.AddScoped<IInsightGenerator, DemoInsightGenerator>();
builder.Services.AddHostedService<RunWorker>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.MapHealthChecks("/api/health");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PersonaUxDbContext>();
    db.Database.EnsureCreated();

    if (!db.TestRuns.Any())
    {
        var runId = Guid.Parse("6c4d9e0a-2f5b-4d30-9a2a-100000000001");
        var run = new TestRun
        {
            Id = runId,
            JourneyName = "Purchase a running shoe",
            Version = "3.2",
            Status = "Completed",
            PersonaCount = 5,
            Score = 72,
            Completion = 68,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-2),
            CompletedAt = DateTimeOffset.UtcNow.AddHours(-1),
            ModelMetadata = "demo-gpt-4o"
        };

        db.TestRuns.Add(run);
        db.Personas.AddRange(
            new Persona { Id = Guid.NewGuid(), Name = "Alex", Role = "Keyboard + screen reader", Traits = "Low vision · Patient", Emoji = "♿" },
            new Persona { Id = Guid.NewGuid(), Name = "Sam", Role = "Neurodivergent", Traits = "Low tolerance for ambiguity", Emoji = "🧠" },
            new Persona { Id = Guid.NewGuid(), Name = "Priya", Role = "New-to-digital user", Traits = "Hindi-speaking · 62", Emoji = "🌍" },
            new Persona { Id = Guid.NewGuid(), Name = "Jordan", Role = "Impatient power user", Traits = "High urgency · Mobile", Emoji = "⚡" });
        db.Findings.AddRange(
            new Finding { Id = Guid.NewGuid(), TestRunId = runId, ExternalId = "UX-101", Title = "Checkout form stalls on email entry", Severity = "Critical", Category = "Behavior", Page = "Checkout", Description = "Assistive personas hesitated over 22 seconds. Persistent guidance was missing.", SuggestedFix = "Use persistent labels and inline validation.", Status = "New", Confidence = 0.94 },
            new Finding { Id = Guid.NewGuid(), TestRunId = runId, ExternalId = "A11Y-044", Title = "Low-contrast bag counter", Severity = "High", Category = "Accessibility", Page = "Global header", Description = "The bag counter is below WCAG AA contrast.", SuggestedFix = "Increase badge contrast to at least 4.5:1.", Status = "In Review", Confidence = 0.99 },
            new Finding { Id = Guid.NewGuid(), TestRunId = runId, ExternalId = "UX-087", Title = "Ambiguous add-to-bag outcome", Severity = "Medium", Category = "Behavior", Page = "Product grid", Description = "Users sought confirmation after adding an item.", SuggestedFix = "Announce updates and show a View bag action.", Status = "Accepted", Confidence = 0.82 });

        for (var i = 0; i < 11; i++)
        {
            db.ReplayEvents.Add(new ReplayEvent
            {
                Id = Guid.NewGuid(), TestRunId = runId, Sequence = i + 1,
                PersonaName = i % 2 == 0 ? "Alex" : "Sam",
                Type = i == 3 ? "Hesitation" : i == 10 ? "Success" : "Click",
                Detail = i == 3 ? "Paused for 22 seconds at email field" : "Synthetic interaction",
                OffsetMs = i * 4200,
                ScreenshotUrl = i % 2 == 0 ? "/api/artifacts/Alex-01-home.png" : "/api/artifacts/Sam-02-bag.png"
            });
        }

        db.Versions.AddRange(
            new VersionSnapshot { Id = Guid.NewGuid(), Name = "3.1", Score = 64, Completion = 57, FindingsCount = 16, CapturedAt = DateTimeOffset.UtcNow.AddDays(-7) },
            new VersionSnapshot { Id = Guid.NewGuid(), Name = "3.2", Score = 72, Completion = 68, FindingsCount = 12, CapturedAt = DateTimeOffset.UtcNow });
        db.SaveChanges();
    }
}

app.MapGet("/api/runs", async (PersonaUxDbContext db, CancellationToken ct) =>
    await db.TestRuns.AsNoTracking().OrderByDescending(r => r.StartedAt)
        .Select(r => new { r.Id, r.JourneyName, r.Version, r.Status, r.PersonaCount, r.Score, r.Completion, r.StartedAt, r.CompletedAt }).ToListAsync(ct));

app.MapPost("/api/runs", async (PersonaUxDbContext db, JsonElement request, CancellationToken ct) =>
{
    var run = new TestRun
    {
        Id = Guid.NewGuid(),
        JourneyName = request.TryGetProperty("journey", out var journey) ? journey.GetString() ?? "Purchase a running shoe" : "Purchase a running shoe",
        Version = request.TryGetProperty("version", out var version) ? version.GetString() ?? "3.2" : "3.2",
        Status = "Running",
        PersonaCount = request.TryGetProperty("personaCount", out var personas) && personas.TryGetInt32(out var count) ? count : 4,
        StartedAt = DateTimeOffset.UtcNow,
        ModelMetadata = "demo-gpt-4o"
    };
    db.TestRuns.Add(run);
    db.AuditRecords.Add(new AuditRecord { Id = Guid.NewGuid(), EntityType = "TestRun", EntityId = run.Id.ToString(), Action = "Started", Actor = "maya@contoso.com", CreatedAt = DateTimeOffset.UtcNow, Details = "{}" });
    await db.SaveChangesAsync(ct);
    return Results.Accepted($"/api/runs/{run.Id}", run);
});

app.MapGet("/api/runs/{id:guid}", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
{
    var run = await db.TestRuns.AsNoTracking().Include(r => r.Findings).Include(r => r.Events).Include(r => r.Screenshots).FirstOrDefaultAsync(r => r.Id == id, ct);
    return run is null ? Results.NotFound() : Results.Ok(run);
});

app.MapDelete("/api/runs/{id:guid}", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
{
    var run = await db.TestRuns.FindAsync([id], ct);
    if (run is null) return Results.NotFound();
    run.Status = "Cancelled"; run.CompletedAt = DateTimeOffset.UtcNow;
    await db.SaveChangesAsync(ct);
    return Results.Ok(run);
});

app.MapGet("/api/runs/{id:guid}/findings", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Findings.AsNoTracking().Include(f => f.Comments).Where(f => f.TestRunId == id).ToListAsync(ct)));

app.MapGet("/api/personas", async (PersonaUxDbContext db, CancellationToken ct) =>
    await db.Personas.AsNoTracking().ToListAsync(ct));

app.MapPost("/api/personas", async (Persona persona, PersonaUxDbContext db, CancellationToken ct) =>
{
    persona.Id = Guid.NewGuid(); db.Personas.Add(persona); await db.SaveChangesAsync(ct);
    return Results.Created($"/api/personas/{persona.Id}", persona);
});

app.MapPut("/api/personas/{id:guid}", async (Guid id, Persona update, PersonaUxDbContext db, CancellationToken ct) =>
{
    var persona = await db.Personas.FindAsync([id], ct); if (persona is null) return Results.NotFound();
    persona.Name = update.Name; persona.Role = update.Role; persona.Traits = update.Traits; persona.Emoji = update.Emoji;
    await db.SaveChangesAsync(ct); return Results.Ok(persona);
});

app.MapDelete("/api/personas/{id:guid}", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
{
    var persona = await db.Personas.FindAsync([id], ct); if (persona is null) return Results.NotFound();
    db.Personas.Remove(persona); await db.SaveChangesAsync(ct); return Results.NoContent();
});

app.MapGet("/api/journeys", async (PersonaUxDbContext db, CancellationToken ct) =>
{
    if (!await db.Journeys.AnyAsync(ct))
    {
        db.Journeys.AddRange(
            new Journey { Id = Guid.NewGuid(), Name = "Purchase a running shoe", Url = "http://localhost:4173", StepsJson = "[\"Open shop\",\"Add to bag\",\"Review checkout\",\"Place order\"]" },
            new Journey { Id = Guid.NewGuid(), Name = "Create an account", Url = "http://localhost:4173", StepsJson = "[\"Open shop\",\"Sign up\",\"Verify\"]" },
            new Journey { Id = Guid.NewGuid(), Name = "Update delivery address", Url = "http://localhost:4173", StepsJson = "[\"Open account\",\"Edit address\",\"Save\"]" });
        await db.SaveChangesAsync(ct);
    }
    return await db.Journeys.AsNoTracking().ToListAsync(ct);
});

app.MapPost("/api/journeys", async (Journey journey, PersonaUxDbContext db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(journey.Name)) return Results.BadRequest(new { error = "Journey name is required" });
    journey.Id = Guid.NewGuid(); db.Journeys.Add(journey); await db.SaveChangesAsync(ct);
    return Results.Created($"/api/journeys/{journey.Id}", journey);
});

app.MapPut("/api/journeys/{id:guid}", async (Guid id, Journey update, PersonaUxDbContext db, CancellationToken ct) =>
{
    var journey = await db.Journeys.FindAsync([id], ct); if (journey is null) return Results.NotFound();
    journey.Name = update.Name; journey.Url = update.Url; journey.StepsJson = update.StepsJson;
    await db.SaveChangesAsync(ct); return Results.Ok(journey);
});

app.MapDelete("/api/journeys/{id:guid}", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
{
    var journey = await db.Journeys.FindAsync([id], ct); if (journey is null) return Results.NotFound();
    db.Journeys.Remove(journey); await db.SaveChangesAsync(ct); return Results.NoContent();
});

app.MapGet("/api/versions", async (PersonaUxDbContext db, CancellationToken ct) =>
    await db.Versions.AsNoTracking().OrderByDescending(v => v.CapturedAt).ToListAsync(ct));

app.MapPost("/api/versions", async (VersionSnapshot version, PersonaUxDbContext db, CancellationToken ct) =>
{
    version.Id = Guid.NewGuid(); version.CapturedAt = DateTimeOffset.UtcNow;
    db.Versions.Add(version); await db.SaveChangesAsync(ct); return Results.Created($"/api/versions/{version.Id}", version);
});

app.MapPost("/api/findings/{id:guid}/status", async (Guid id, FindingStatusUpdate update, PersonaUxDbContext db, CancellationToken ct) =>
{
    var finding = await db.Findings.FindAsync([id], ct); if (finding is null) return Results.NotFound();
    var allowed = new[] { "New", "In Review", "Accepted", "Fixed", "Retested", "Closed" };
    if (!allowed.Contains(update.Status)) return Results.BadRequest(new { error = "Invalid workflow state" });
    finding.Status = update.Status;
    db.Reviews.Add(new Review { Id = Guid.NewGuid(), FindingId = id, State = finding.Status, ReviewerId = Guid.Empty, UpdatedAt = DateTimeOffset.UtcNow });
    db.AuditRecords.Add(new AuditRecord { Id = Guid.NewGuid(), EntityType = "Finding", EntityId = id.ToString(), Action = "StatusChanged", Actor = "maya@contoso.com", CreatedAt = DateTimeOffset.UtcNow, Details = JsonSerializer.Serialize(new { update.Status }) });
    await db.SaveChangesAsync(ct); return Results.Ok(finding);
});

app.MapPost("/api/findings/{id:guid}/comments", async (Guid id, ReviewCommentInput input, PersonaUxDbContext db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(input.Body)) return Results.BadRequest(new { error = "Comment is required" });
    var comment = new ReviewComment { Id = Guid.NewGuid(), FindingId = id, Author = "maya@contoso.com", Body = input.Body.Trim(), CreatedAt = DateTimeOffset.UtcNow };
    db.ReviewComments.Add(comment); await db.SaveChangesAsync(ct); return Results.Ok(comment);
});

app.MapGet("/api/compare", async (PersonaUxDbContext db, CancellationToken ct) =>
{
    var versions = await db.Versions.AsNoTracking().OrderBy(v => v.CapturedAt).ToListAsync(ct);
    var before = versions.Count > 1 ? versions[^2] : new VersionSnapshot { Name = "3.1", Score = 64, Completion = 57, FindingsCount = 16 };
    var after = versions.LastOrDefault() ?? new VersionSnapshot { Name = "3.2", Score = 72, Completion = 68, FindingsCount = 12 };
    return Results.Ok(new
    {
        before, after,
        delta = new { score = after.Score - before.Score, completion = after.Completion - before.Completion, findings = after.FindingsCount - before.FindingsCount },
        changes = new[]
        {
            new { ExternalId = "UX-101", State = "Unchanged", Title = "Checkout form stalls on email entry" },
            new { ExternalId = "A11Y-044", State = "New", Title = "Low-contrast bag counter" },
            new { ExternalId = "UX-087", State = "Resolved", Title = "Ambiguous add-to-bag outcome" }
        }
    });
});

app.MapGet("/api/runs/{id:guid}/replay", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
    await db.ReplayEvents.AsNoTracking().Where(e => e.TestRunId == id).OrderBy(e => e.Sequence).ToListAsync(ct));

app.MapGet("/api/runs/{id:guid}/report", async (Guid id, PersonaUxDbContext db, IInsightGenerator insights, CancellationToken ct) =>
{
    var run = await db.TestRuns.Include(r => r.Findings).FirstOrDefaultAsync(r => r.Id == id, ct);
    if (run is null) return Results.NotFound();
    var summary = await insights.GenerateExecutiveSummaryAsync(run, ct);
    return Results.Json(new
    {
        run.Id, run.JourneyName, run.Version, run.Status, run.Score, run.Completion, run.StartedAt, run.CompletedAt, summary,
        provenance = new { automation = "Playwright", accessibility = "Axe-Core WCAG 2 AA", ai = run.ModelMetadata },
        findings = run.Findings.Select(f => new { f.ExternalId, f.Title, f.Severity, f.Category, f.Page, f.Description, f.SuggestedFix, f.Status, f.Confidence })
    });
});

app.MapGet("/api/runs/{id:guid}/export", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
{
    var run = await db.TestRuns.Include(r => r.Findings).FirstOrDefaultAsync(r => r.Id == id, ct);
    if (run is null) return Results.NotFound();
    var json = JsonSerializer.SerializeToUtf8Bytes(new
    {
        run.Id, run.JourneyName, run.Version, run.Score, run.Completion,
        findings = run.Findings.Select(f => new { f.ExternalId, f.Title, f.Severity, f.Status, f.SuggestedFix })
    }, new JsonSerializerOptions { WriteIndented = true });
    return Results.File(json, "application/json", $"personaux-{id}.json");
});

app.MapGet("/api/artifacts/{fileName}", (string fileName, IWebHostEnvironment environment) =>
{
    if (fileName.IndexOfAny(new[] { '/', '\\' }) >= 0 || fileName.Contains(".."))
        return Results.BadRequest(new { error = "Invalid artifact name" });

    var artifact = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "automation", "artifacts", fileName));
    if (!File.Exists(artifact))
        return Results.NotFound();

    var contentType = artifact.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
        ? "image/png"
        : "application/octet-stream";
    return Results.File(File.OpenRead(artifact), contentType, fileName);
});

app.MapGet("/api/runs/{id:guid}/jira", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
{
    var run = await db.TestRuns.Include(r => r.Findings).FirstOrDefaultAsync(r => r.Id == id, ct);
    if (run is null) return Results.NotFound();
    var tickets = run.Findings.Select(f => new
    {
        fields = new
        {
            project = new { key = "UX" },
            summary = $"[{f.Severity}] {f.Title}",
            description = $"PersonaUX finding {f.ExternalId}\n\nPage: {f.Page}\nCategory: {f.Category}\nConfidence: {f.Confidence:P0}\n\nEvidence:\n{f.Description}\n\nSuggested fix:\n{f.SuggestedFix}",
            issuetype = new { name = "Bug" },
            labels = new[] { "persona-ux", f.Category.ToLowerInvariant(), f.Status.Replace(" ", "-").ToLowerInvariant() },
            priority = new { name = f.Severity switch { "Critical" => "Highest", "High" => "High", "Medium" => "Medium", _ => "Low" } }
        }
    });
    return Results.Ok(new { issueType = "Jira create-issue payload", runId = id, tickets });
});

app.MapGet("/api/runs/{id:guid}/heatmap", async (Guid id, PersonaUxDbContext db, CancellationToken ct) =>
{
    var events = await db.ReplayEvents.AsNoTracking().Where(e => e.TestRunId == id).OrderBy(e => e.Sequence).ToListAsync(ct);
    var heatmap = events.GroupBy(e => e.PersonaName).Select(group => new
    {
        persona = group.Key,
        abandonmentRisk = group.Any(e => e.Type == "Hesitation") ? "High" : group.Any(e => e.Type == "Progress") ? "Medium" : "Low",
        frictionEvents = group.Count(e => e.Type is "Hesitation" or "Axe scan" or "AI insight"),
        timeline = group.Select(e => new { e.Sequence, e.Type, e.Detail, e.OffsetMs }).ToArray()
    });
    return Results.Ok(new { journey = "Purchase a running shoe", heatmap });
});

app.MapPost("/api/chat", async (ChatRequest request, PersonaUxDbContext db, CancellationToken ct) =>
{
    var question = request.Question?.Trim() ?? "";
    if (question.Length == 0) return Results.BadRequest(new { error = "Question is required" });
    var lower = question.ToLowerInvariant();
    TestRun? run = null;
    if (request.RunId is not null)
        run = await db.TestRuns.Include(r => r.Findings).Include(r => r.Events).FirstOrDefaultAsync(r => r.Id == request.RunId, ct);

    string answer;
    if (lower.Contains("top") || lower.Contains("finding") || lower.Contains("issue") || lower.Contains("fix"))
    {
        var findings = await db.Findings.AsNoTracking().Where(f => run == null || f.TestRunId == run.Id).OrderByDescending(f => f.Confidence).Take(3).ToListAsync(ct);
        var highest = findings.FirstOrDefault();
        answer = highest is null
            ? "No findings are persisted for this run yet. Start a test run and wait for Playwright evidence ingestion."
            : $"The top finding is {highest.ExternalId}: {highest.Title}. {highest.Description} Recommended fix: {highest.SuggestedFix}";
    }
    else if (lower.Contains("persona") || lower.Contains("alex") || lower.Contains("sam") || lower.Contains("priya"))
    {
        var personas = await db.Personas.AsNoTracking().Select(p => $"{p.Name} — {p.Role}: {p.Traits}").ToListAsync(ct);
        answer = personas.Count == 0
            ? "Alex, Sam, and Priya are the primary personas: low-vision keyboard, neurodivergent, and first-time non-native English users."
            : $"The tested personas are {string.Join("; ", personas)}.";
    }
    else if (lower.Contains("replay") || lower.Contains("step") || lower.Contains("screen"))
    {
        var events = await db.ReplayEvents.AsNoTracking().Where(e => run == null || e.TestRunId == run.Id).OrderBy(e => e.Sequence).Take(12).ToListAsync(ct);
        answer = events.Count == 0
            ? "No replay events are persisted yet. A completed agent run will populate persona steps and screenshots."
            : $"Replay includes {events.Count} recorded events. The latest step is {events.Last().PersonaName}: {events.Last().Detail}. Use the timeline controls to scrub or filter personas.";
    }
    else if (lower.Contains("version") || lower.Contains("compare") || lower.Contains("before") || lower.Contains("after"))
    {
        answer = "Version 3.2 improved UX health from 64 to 72, completion from 57% to 68%, and reduced findings from 16 to 12."
            + " Use the Versions view to inspect unchanged, new, and resolved findings.";
    }
    else if (lower.Contains("heatmap") || lower.Contains("abandon") || lower.Contains("risk"))
    {
        answer = "The abandonment heatmap shows persona-specific friction. Alex and Sam should receive priority because assistive validation and ambiguity can increase hesitation and abandonment.";
    }
    else if (lower.Contains("run") || lower.Contains("start") || lower.Contains("test"))
    {
        answer = run is null
            ? "Start a run from New test run. The agent launches Alex, Sam, and Priya in isolated Playwright contexts, scans accessibility, captures evidence, and creates findings."
            : $"Run {run.Id} is {run.Status}. It tested {run.PersonaCount} personas on {run.JourneyName}.";
    }
    else
    {
        answer = "I can explain the top UX findings, persona behavior, replay steps, screenshots, version comparison, abandonment heatmap, and recommended fixes. What would you like to investigate?";
    }

    return Results.Ok(new { answer, source = "PersonaUX persisted workspace context", runId = run?.Id });
});

public record FindingStatusUpdate(string Status);
public record ReviewCommentInput(string Body);
public record ChatRequest(string Question, Guid? RunId);
