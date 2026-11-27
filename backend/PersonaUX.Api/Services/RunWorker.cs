using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PersonaUX.Api.Data;
using PersonaUX.Api.Models;

namespace PersonaUX.Api.Services;

public class RunWorker(IServiceScopeFactory scopeFactory, IConfiguration configuration, IWebHostEnvironment environment, ILogger<RunWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(1000, stoppingToken);

                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<PersonaUxDbContext>();
                var run = await db.TestRuns
                    .Where(r => r.Status == "Running")
                    .OrderBy(r => r.StartedAt)
                    .FirstOrDefaultAsync(stoppingToken);

                if (run is null) continue;

                await RecordProgressAsync(db, run, "Opening isolated browser contexts", 1);
                var playwrightSucceeded = await RunWithRetryAsync(run, stoppingToken);

                if (stoppingToken.IsCancellationRequested) return;

                if (!await db.TestRuns.AnyAsync(r => r.Id == run.Id && r.Status == "Cancelled", stoppingToken))
                {
                    await RecordProgressAsync(db, run, "Running Axe-Core accessibility checks", 6);
                    await RecordProgressAsync(db, run, "Ingesting persona replay evidence", 9);
                    await IngestPlaywrightEvidenceAsync(db, run, playwrightSucceeded);

                    run.Status = "Completed";
                    run.CompletedAt = DateTimeOffset.UtcNow;
                    run.Score = playwrightSucceeded ? 72 : 68;
                    run.Completion = playwrightSucceeded ? 68 : 54;
                    await db.SaveChangesAsync(stoppingToken);
                    logger.LogInformation("Completed agent run {RunId}; PlaywrightSucceeded={Succeeded}", run.Id, playwrightSucceeded);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Playwright orchestration error");
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<PersonaUxDbContext>();
                    var run = await db.TestRuns.Where(r => r.Status == "Running").OrderBy(r => r.StartedAt).FirstOrDefaultAsync();
                    if (run is not null)
                    {
                        run.Status = "Failed";
                        run.CompletedAt = DateTimeOffset.UtcNow;
                        await db.SaveChangesAsync();
                    }
                }
                catch { }
            }
        }
    }

    private async Task<bool> RunWithRetryAsync(TestRun run, CancellationToken stoppingToken)
    {
        var automationRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "automation"));
        if (!Directory.Exists(automationRoot))
        {
            logger.LogWarning("Automation workspace {AutomationRoot} was not found. Run remains demo-safe.", automationRoot);
            await Task.Delay(1800, stoppingToken);
            return false;
        }

        Directory.CreateDirectory(Path.Combine(automationRoot, "artifacts"));

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(5));

            var startInfo = new ProcessStartInfo
            {
                FileName = OperatingSystem.IsWindows() ? "npm.cmd" : "npm",
                Arguments = "run test",
                WorkingDirectory = automationRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.Environment["PERSONAUX_RUN_ID"] = run.Id.ToString();
            startInfo.Environment["PERSONAUX_JOURNEY"] = run.JourneyName;

            try
            {
                using var process = new Process { StartInfo = startInfo };
                if (!process.Start()) throw new InvalidOperationException("Could not start Playwright process");

                var output = await process.StandardOutput.ReadToEndAsync(timeout.Token);
                var error = await process.StandardError.ReadToEndAsync(timeout.Token);
                await process.WaitForExitAsync(timeout.Token);

                if (process.ExitCode == 0)
                {
                    logger.LogInformation("Playwright run for {RunId} completed successfully", run.Id);
                    return true;
                }

                logger.LogWarning("Playwright attempt {Attempt} exited {ExitCode}: {Error}", attempt, process.ExitCode, error);
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Playwright attempt {Attempt} timed out", attempt);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Playwright attempt {Attempt} could not start", attempt);
            }

            if (attempt == 1) await Task.Delay(1000, stoppingToken);
        }

        logger.LogWarning("Playwright unavailable or exhausted retries for run {RunId}; retaining demo-safe fallback evidence", run.Id);
        return false;
    }

    private async Task RecordProgressAsync(PersonaUxDbContext db, TestRun run, string detail, int sequence)
    {
        if (!await db.ReplayEvents.AnyAsync(e => e.TestRunId == run.Id && e.Sequence == sequence))
        {
            db.ReplayEvents.Add(new ReplayEvent
            {
                Id = Guid.NewGuid(),
                TestRunId = run.Id,
                Sequence = sequence,
                PersonaName = sequence % 2 == 0 ? "Sam" : "Alex",
                Type = sequence == 6 ? "Axe scan" : sequence == 9 ? "AI insight" : "Progress",
                Detail = detail,
                OffsetMs = sequence * 4200,
                ScreenshotUrl = sequence >= 6 ? $"/api/artifacts/run-{run.Id}-step-{sequence}.png" : ""
            });
            await db.SaveChangesAsync();
        }
    }

    private async Task IngestPlaywrightEvidenceAsync(PersonaUxDbContext db, TestRun run, bool playwrightSucceeded)
    {
        var artifacts = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "automation", "artifacts"));
        if (!Directory.Exists(artifacts)) { await SeedRunEvidenceAsync(db, run); return; }

        var personaNames = new[] { "Alex", "Sam", "Priya" };
        var sequence = 10;
        foreach (var persona in personaNames)
        {
            var timelineFile = Path.Combine(artifacts, $"{persona}-timeline.json");
            if (!File.Exists(timelineFile)) continue;

            await using var stream = File.OpenRead(timelineFile);
            using var document = await System.Text.Json.JsonDocument.ParseAsync(stream);
            if (!document.RootElement.TryGetProperty("timeline", out var timeline)) continue;

            foreach (var eventElement in timeline.EnumerateArray())
            {
                var type = eventElement.TryGetProperty("type", out var typeValue) ? typeValue.GetString() ?? "Event" : "Event";
                var detail = eventElement.TryGetProperty("detail", out var detailValue) ? detailValue.GetString() ?? "" : "";
                var offset = eventElement.TryGetProperty("offsetMs", out var offsetValue) && offsetValue.TryGetInt32(out var ms) ? ms : 0;
                var screenshot = type switch
                {
                    "Navigate" => $"/api/artifacts/{persona}-01-home.png",
                    "Click" or "Success" => $"/api/artifacts/{persona}-03-success.png",
                    _ => $"/api/artifacts/{persona}-02-bag.png"
                };

                db.ReplayEvents.Add(new ReplayEvent
                {
                    Id = Guid.NewGuid(), TestRunId = run.Id, Sequence = sequence++, PersonaName = persona,
                    Type = type, Detail = detail, OffsetMs = offset, ScreenshotUrl = screenshot
                });
            }

            foreach (var suffix in new[] { "01-home", "02-bag", "03-success" })
            {
                var fileName = $"{persona}-{suffix}.png";
                if (File.Exists(Path.Combine(artifacts, fileName)))
                    db.Screenshots.Add(new Screenshot
                    {
                        Id = Guid.NewGuid(), TestRunId = run.Id, PersonaName = persona,
                        Url = $"/api/artifacts/{fileName}", AltText = $"Synthetic {persona} journey screenshot: {suffix}", CapturedAt = DateTimeOffset.UtcNow
                    });
            }
        }

        foreach (var persona in personaNames)
        {
            var axeFile = Path.Combine(artifacts, $"{persona}-axe.json");
            if (!File.Exists(axeFile)) continue;

            await using var stream = File.OpenRead(axeFile);
            using var document = await System.Text.Json.JsonDocument.ParseAsync(stream);
            if (!document.RootElement.TryGetProperty("violations", out var violations)) continue;
            foreach (var violation in violations.EnumerateArray())
            {
                var id = violation.TryGetProperty("id", out var idValue) ? idValue.GetString() ?? "A11Y" : "A11Y";
                var help = violation.TryGetProperty("help", out var helpValue) ? helpValue.GetString() ?? "Accessibility issue" : "Accessibility issue";
                var impact = violation.TryGetProperty("impact", out var impactValue) ? impactValue.GetString() : null;
                db.Findings.Add(new Finding
                {
                    Id = Guid.NewGuid(), TestRunId = run.Id, ExternalId = $"A11Y-{id}-{persona}".ToUpperInvariant(),
                    Title = help, Severity = impact == "critical" ? "Critical" : impact == "serious" ? "High" : "Medium",
                    Category = "Accessibility", Page = "DemoShop storefront", Description = $"Axe-Core detected {id} for the {persona} persona.",
                    SuggestedFix = "Update labels, semantics, focus behavior, or text contrast and rerun the accessibility scan.", Status = "New", Confidence = 0.99
                });
            }
        }

        if (!await db.Findings.AnyAsync(f => f.TestRunId == run.Id))
        {
            db.Findings.Add(new Finding
            {
                Id = Guid.NewGuid(), TestRunId = run.Id, ExternalId = "UX-AGENT-001",
                Title = "Checkout journey completed without detected blocking friction",
                Severity = "Medium", Category = "Behavior", Page = "Checkout",
                Description = playwrightSucceeded ? "Alex, Sam, and Priya completed the purchase journey during automated execution." : "Playwright evidence was unavailable; a demo-safe result was used.",
                SuggestedFix = "Retain confirmation feedback and monitor real-user hesitation for future releases.", Status = "Accepted", Confidence = 0.82
            });
        }

        await db.SaveChangesAsync();
    }
}

public interface IInsightGenerator
{
    Task<string> GenerateExecutiveSummaryAsync(TestRun run, CancellationToken cancellationToken);
}

public class DemoInsightGenerator(IConfiguration config) : IInsightGenerator
{
    public async Task<string> GenerateExecutiveSummaryAsync(TestRun run, CancellationToken cancellationToken)
    {
        var endpoint = config["AzureOpenAI:Endpoint"]?.Trim().TrimEnd('/');
        var deployment = config["AzureOpenAI:Deployment"]?.Trim();
        var apiKey = config["AzureOpenAI:ApiKey"]?.Trim();
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(deployment) || string.IsNullOrWhiteSpace(apiKey))
            return "Demo-safe GPT-4o simulation: persona hesitation and low-contrast controls are the largest abandonment risks. Prioritize persistent checkout labels and accessible badge contrast.";

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.Add("api-key", apiKey);
            var url = $"{endpoint}/openai/deployments/{deployment}/chat/completions?api-version=2024-10-21";
            var prompt = $"Analyze this synthetic UX test run. Journey: {run.JourneyName}. Score: {run.Score}. Completion: {run.Completion}%. Describe behavioral friction, accessibility risk, priority, and three fixes. Keep it under 180 words.";
            var payload = new
            {
                messages = new[]
                {
                    new { role = "system", content = "You are an enterprise UX research lead. Be evidence-based and accessible." },
                    new { role = "user", content = prompt }
                },
                temperature = 0.2,
                max_tokens = 400
            };
            using var response = await client.PostAsJsonAsync(url, payload, cancellationToken);
            if (!response.IsSuccessStatusCode) return "Azure OpenAI request failed; demo-safe fallback insight is used.";
            using var document = await System.Text.Json.JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            return document.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()
                ?? "Azure OpenAI returned no summary.";
        }
        catch (Exception)
        {
            return "Azure OpenAI unavailable; demo-safe fallback insight is used.";
        }
    }
}
