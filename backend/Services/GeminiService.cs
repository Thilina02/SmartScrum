using System.Text.Json;
using System.Text.RegularExpressions;

namespace SmartScrum.Api.Services;

public interface IGeminiService
{
    Task<RefineResult> RefineIssueAsync(string title, string? description, CancellationToken ct = default);
    Task<EstimateResult> EstimateIssueAsync(string title, string description, CancellationToken ct = default);
    Task<SprintHealthResult> AnalyzeSprintHealthAsync(SprintHealthInput input, CancellationToken ct = default);
}

public record RefineResult(string Title, string Description, string AcceptanceCriteria);
public record EstimateResult(int StoryPoints, List<string> Labels);
public record SprintHealthInput(
    string SprintName,
    int TodoCount,
    int InProgressCount,
    int DoneCount,
    int DaysRemaining,
    List<string> IssueSummaries
);
public record SprintHealthResult(string Assessment, string RiskLevel, List<string> Recommendations);

public class GeminiService(IConfiguration config, IHttpClientFactory httpClientFactory, ILogger<GeminiService> logger)
    : IGeminiService
{
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.6-flash:generateContent";
    
    public async Task<RefineResult> RefineIssueAsync(string title, string? description, CancellationToken ct = default)
    {
        var prompt = $$"""
            You are an expert Agile Product Owner. Transform this brief task into a complete user story.

            Input title: {{title}}
            Input description: {{description ?? "None"}}

            Respond ONLY with valid JSON (no markdown fences):
            {
              "title": "improved title",
              "description": "As a [user], I want [goal] so that [benefit]. Include technical context.",
              "acceptanceCriteria": "Bullet list of explicit technical acceptance criteria, one per line starting with -"
            }
            """;

        var json = await CallGeminiAsync(prompt, ct);
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new RefineResult(
            root.GetProperty("title").GetString() ?? title,
            root.GetProperty("description").GetString() ?? description ?? "",
            root.GetProperty("acceptanceCriteria").GetString() ?? ""
        );
    }

    public async Task<EstimateResult> EstimateIssueAsync(string title, string description, CancellationToken ct = default)
    {
        var prompt = $$"""
            You are a senior tech lead. Analyze this issue and return structured metadata.

            Title: {{title}}
            Description: {{description}}

            Respond ONLY with valid JSON (no markdown fences):
            {
              "storyPoints": 1 or 3 or 5 or 8,
              "labels": ["#backend", "#frontend", etc. - 2 to 5 relevant tech labels with # prefix]
            }

            Story points must be exactly one of: 1, 3, 5, 8.
            """;

        var json = await CallGeminiAsync(prompt, ct);
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var points = root.GetProperty("storyPoints").GetInt32();
        if (points is not (1 or 3 or 5 or 8)) points = 3;

        var labels = root.GetProperty("labels").EnumerateArray()
            .Select(e => e.GetString() ?? "")
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        return new EstimateResult(points, labels);
    }

    public async Task<SprintHealthResult> AnalyzeSprintHealthAsync(SprintHealthInput input, CancellationToken ct = default)
    {
        var issuesText = string.Join("\n", input.IssueSummaries);
        var prompt = $$"""
            You are a Sprint Health AI assistant for project managers.

            Sprint: {{input.SprintName}}
            Days remaining: {{input.DaysRemaining}}
            Todo: {{input.TodoCount}} | In Progress: {{input.InProgressCount}} | Done: {{input.DoneCount}}

            Active issues:
            {{issuesText}}

            Respond ONLY with valid JSON (no markdown fences):
            {
              "assessment": "2-3 sentence executive health summary with emoji if appropriate",
              "riskLevel": "low" or "medium" or "high",
              "recommendations": ["actionable recommendation 1", "recommendation 2"]
            }
            """;

        var json = await CallGeminiAsync(prompt, ct);
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var recommendations = root.GetProperty("recommendations").EnumerateArray()
            .Select(e => e.GetString() ?? "")
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .ToList();

        return new SprintHealthResult(
            root.GetProperty("assessment").GetString() ?? "Unable to assess sprint health.",
            root.GetProperty("riskLevel").GetString() ?? "medium",
            recommendations
        );
    }

    private async Task<string> CallGeminiAsync(string prompt, CancellationToken ct)
    {
        var apiKey = config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Gemini API key is not configured. Set Gemini:ApiKey in appsettings or environment.");

        var client = httpClientFactory.CreateClient("Gemini");
        var payload = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                temperature = 0.3,
                maxOutputTokens = 1024
            }
        };

        var response = await client.PostAsJsonAsync($"{BaseUrl}?key={apiKey}", payload, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Gemini API error: {Status} {Body}", response.StatusCode, body);
            throw new HttpRequestException($"Gemini API returned {response.StatusCode}");
        }

        using var doc = JsonDocument.Parse(body);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? "{}";

        return ExtractJson(text);
    }

    private static string ExtractJson(string text)
    {
        var trimmed = text.Trim();
        var fenceMatch = Regex.Match(trimmed, @"```(?:json)?\s*([\s\S]*?)```", RegexOptions.IgnoreCase);
        if (fenceMatch.Success)
            return fenceMatch.Groups[1].Value.Trim();

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');
        if (start >= 0 && end > start)
            return trimmed[start..(end + 1)];

        return trimmed;
    }
}