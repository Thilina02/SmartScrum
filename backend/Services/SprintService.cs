using Microsoft.EntityFrameworkCore;
using SmartScrum.Api.Data;
using SmartScrum.Api.DTOs;
using SmartScrum.Api.Models;

namespace SmartScrum.Api.Services;

public class SprintService(AppDbContext db, IGeminiService gemini, AuthorizationService auth)
{
    public async Task<List<SprintSummaryDto>> GetAllAsync(int teamId, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct)) return [];

        var sprints = await db.Sprints
            .Include(s => s.Issues)
            .Where(s => s.TeamId == teamId)
            .OrderByDescending(s => s.IsActive)
            .ThenByDescending(s => s.StartDate)
            .ToListAsync(ct);

        return sprints.Select(MapToSummary).ToList();
    }

    public async Task<SprintSummaryDto?> GetActiveAsync(int teamId, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct)) return null;

        var sprint = await db.Sprints
            .Include(s => s.Issues)
            .FirstOrDefaultAsync(s => s.TeamId == teamId && s.IsActive, ct);

        return sprint is null ? null : MapToSummary(sprint);
    }

    public async Task<SprintHealthResponse> GetHealthAsync(int sprintId, int teamId, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct))
            throw new UnauthorizedAccessException("Cannot access team");

        var sprint = await db.Sprints
            .Include(s => s.Issues)
            .FirstOrDefaultAsync(s => s.Id == sprintId && s.TeamId == teamId, ct)
            ?? throw new KeyNotFoundException($"Sprint {sprintId} not found");

        var daysRemaining = Math.Max(0, (sprint.EndDate.Date - DateTime.UtcNow.Date).Days);
        var summaries = sprint.Issues
            .Where(i => i.Status != IssueStatus.Done)
            .Select(i => $"#{i.Id} [{i.Status}] {i.Title} ({i.StoryPoints ?? 0} pts, {string.Join(", ", i.Labels)})")
            .ToList();

        var input = new SprintHealthInput(
            sprint.Name,
            sprint.Issues.Count(i => i.Status == IssueStatus.Todo),
            sprint.Issues.Count(i => i.Status == IssueStatus.InProgress),
            sprint.Issues.Count(i => i.Status == IssueStatus.Done),
            daysRemaining,
            summaries
        );

        var result = await gemini.AnalyzeSprintHealthAsync(input, ct);
        return new SprintHealthResponse(result.Assessment, result.RiskLevel, result.Recommendations);
    }

    private static SprintSummaryDto MapToSummary(Sprint sprint)
    {
        var daysRemaining = Math.Max(0, (sprint.EndDate.Date - DateTime.UtcNow.Date).Days);
        return new SprintSummaryDto(
            sprint.Id,
            sprint.Name,
            sprint.StartDate,
            sprint.EndDate,
            sprint.IsActive,
            sprint.Issues.Count(i => i.Status == IssueStatus.Todo),
            sprint.Issues.Count(i => i.Status == IssueStatus.InProgress),
            sprint.Issues.Count(i => i.Status == IssueStatus.Done),
            daysRemaining
        );
    }
}

public class ActivityService(AppDbContext db, AuthorizationService auth)
{
    public async Task<List<ActivityLogDto>> GetRecentAsync(int teamId, int limit = 50, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct)) return [];

        return await db.ActivityLogs
            .Include(a => a.User)
            .Where(a => a.TeamId == teamId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(limit)
            .Select(a => new ActivityLogDto(
                a.Id,
                a.Message,
                a.ActionType,
                a.IssueId,
                a.TeamId,
                a.User != null ? a.User.FullName : null,
                a.CreatedAt))
            .ToListAsync(ct);
    }
}
