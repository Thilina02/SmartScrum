using Microsoft.EntityFrameworkCore;
using SmartScrum.Api.Data;
using SmartScrum.Api.DTOs;
using SmartScrum.Api.Hubs;
using SmartScrum.Api.Models;

namespace SmartScrum.Api.Services;

public class IssueService(
    AppDbContext db,
    IActivityNotifier notifier,
    IGeminiService gemini,
    IServiceScopeFactory scopeFactory,
    ICurrentUserService currentUser,
    AuthorizationService auth,
    ILogger<IssueService> logger)
{
    public async Task<List<IssueDto>> GetAllAsync(int teamId, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct))
            return [];

        var issues = await db.Issues
            .Include(i => i.Assignee)
            .Include(i => i.CreatedBy)
            .Where(i => i.TeamId == teamId)
            .OrderByDescending(i => i.UpdatedAt)
            .ToListAsync(ct);

        return issues.Select(MapToDto).ToList();
    }

    public async Task<IssueDto?> GetByIdAsync(int id, int teamId, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct)) return null;

        var issue = await db.Issues
            .Include(i => i.Assignee)
            .Include(i => i.CreatedBy)
            .FirstOrDefaultAsync(i => i.Id == id && i.TeamId == teamId, ct);

        return issue is null ? null : MapToDto(issue);
    }

    public async Task<(IssueDto? Issue, string? Error)> CreateAsync(int teamId, CreateIssueRequest request, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue) return (null, "Unauthorized");
        if (!await auth.CanWriteIssuesAsync(teamId, ct)) return (null, "Insufficient permissions");

        if (request.AssigneeId.HasValue)
        {
            var assigneeInTeam = await db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == request.AssigneeId, ct);
            if (!assigneeInTeam) return (null, "Assignee is not a team member");
        }

        var issue = new Issue
        {
            Title = request.Title,
            Description = request.Description ?? "",
            SprintId = request.SprintId,
            TeamId = teamId,
            AssigneeId = request.AssigneeId,
            CreatedById = currentUser.UserId.Value
        };

        db.Issues.Add(issue);
        await db.AddActivityAsync($"Created issue: {issue.Title}", "create", null, teamId, currentUser.UserId);
        await db.SaveChangesAsync(ct);

        var issueId = issue.Id;
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var scopedDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var scopedGemini = scope.ServiceProvider.GetRequiredService<IGeminiService>();
                var scopedNotifier = scope.ServiceProvider.GetRequiredService<IActivityNotifier>();
                await AutoEstimateAsync(scopedDb, scopedGemini, scopedNotifier, issueId, teamId, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Auto-estimate failed for issue {Id}", issueId);
            }
        }, ct);

        await notifier.NotifyActivityAsync(teamId, $"Created issue #{issue.Id}: {issue.Title}", "create", issue.Id);
        await db.Entry(issue).Reference(i => i.CreatedBy).LoadAsync(ct);
        return (MapToDto(issue), null);
    }

    public async Task<(IssueDto? Issue, string? Error)> UpdateAsync(int id, int teamId, UpdateIssueRequest request, CancellationToken ct = default)
    {
        var issue = await db.Issues
            .Include(i => i.Assignee)
            .Include(i => i.CreatedBy)
            .FirstOrDefaultAsync(i => i.Id == id && i.TeamId == teamId, ct);

        if (issue is null) return (null, "Issue not found");
        if (!await auth.CanModifyIssueAsync(issue, ct)) return (null, "Insufficient permissions");

        if (request.AssigneeId.HasValue)
        {
            var assigneeInTeam = await db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == request.AssigneeId, ct);
            if (!assigneeInTeam) return (null, "Assignee is not a team member");
            issue.AssigneeId = request.AssigneeId;
        }

        if (request.Title is not null) issue.Title = request.Title;
        if (request.Description is not null) issue.Description = request.Description;
        if (request.AcceptanceCriteria is not null) issue.AcceptanceCriteria = request.AcceptanceCriteria;
        if (request.StoryPoints is not null) issue.StoryPoints = request.StoryPoints;
        if (request.Labels is not null) issue.Labels = request.Labels;
        if (request.SprintId is not null) issue.SprintId = request.SprintId;

        if (request.Status is not null && Enum.TryParse<IssueStatus>(request.Status, true, out var status))
        {
            var oldStatus = issue.Status;
            issue.Status = status;
            if (oldStatus != status)
            {
                await db.AddActivityAsync(
                    $"Moved #{issue.Id} from {oldStatus} to {status}",
                    "move",
                    issue.Id,
                    teamId,
                    currentUser.UserId);
            }
        }

        issue.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        await notifier.NotifyActivityAsync(teamId, $"Updated issue #{issue.Id}", "update", issue.Id);
        await notifier.NotifyIssueUpdatedAsync(teamId, issue.Id);
        return (MapToDto(issue), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id, int teamId, CancellationToken ct = default)
    {
        var issue = await db.Issues.FirstOrDefaultAsync(i => i.Id == id && i.TeamId == teamId, ct);
        if (issue is null) return (false, "Issue not found");
        if (!await auth.CanDeleteIssueAsync(issue, ct)) return (false, "Insufficient permissions");

        db.Issues.Remove(issue);
        await db.AddActivityAsync($"Deleted issue #{id}: {issue.Title}", "delete", id, teamId, currentUser.UserId);
        await db.SaveChangesAsync(ct);

        await notifier.NotifyActivityAsync(teamId, $"Deleted issue #{id}", "delete", id);
        return (true, null);
    }

    public async Task<RefineIssueResponse> RefineAsync(RefineIssueRequest request, CancellationToken ct = default)
    {
        var result = await gemini.RefineIssueAsync(request.Title, request.Description, ct);
        return new RefineIssueResponse(result.Title, result.Description, result.AcceptanceCriteria);
    }

    public async Task<(EstimateIssueResponse? Response, string? Error)> EstimateAsync(int id, int teamId, CancellationToken ct = default)
    {
        var issue = await db.Issues.FirstOrDefaultAsync(i => i.Id == id && i.TeamId == teamId, ct);
        if (issue is null) return (null, "Issue not found");
        if (!await auth.CanModifyIssueAsync(issue, ct)) return (null, "Insufficient permissions");

        var result = await gemini.EstimateIssueAsync(issue.Title, issue.Description, ct);
        issue.StoryPoints = result.StoryPoints;
        issue.Labels = result.Labels;
        issue.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        await notifier.NotifyActivityAsync(
            teamId,
            $"AI estimated #{id}: {result.StoryPoints} pts, labels: {string.Join(", ", result.Labels)}",
            "ai_estimate",
            id);
        await notifier.NotifyIssueUpdatedAsync(teamId, id);

        return (new EstimateIssueResponse(result.StoryPoints, result.Labels), null);
    }

    private static async Task AutoEstimateAsync(
        AppDbContext scopedDb,
        IGeminiService scopedGemini,
        IActivityNotifier scopedNotifier,
        int issueId,
        int teamId,
        CancellationToken ct)
    {
        var issue = await scopedDb.Issues.FindAsync([issueId], ct);
        if (issue is null) return;

        var result = await scopedGemini.EstimateIssueAsync(issue.Title, issue.Description, ct);
        issue.StoryPoints = result.StoryPoints;
        issue.Labels = result.Labels;
        issue.UpdatedAt = DateTime.UtcNow;
        await scopedDb.SaveChangesAsync(ct);

        await scopedNotifier.NotifyActivityAsync(
            teamId,
            $"AI auto-labeled #{issueId}: {result.StoryPoints} pts",
            "ai_auto",
            issueId);
        await scopedNotifier.NotifyIssueUpdatedAsync(teamId, issueId);
    }

    private static IssueDto MapToDto(Issue issue) => new(
        issue.Id,
        issue.Title,
        issue.Description,
        issue.AcceptanceCriteria,
        issue.Status.ToString(),
        issue.StoryPoints,
        issue.Labels,
        issue.SprintId,
        issue.TeamId,
        issue.AssigneeId,
        issue.Assignee?.FullName,
        issue.CreatedById,
        issue.CreatedBy?.FullName ?? "Unknown",
        issue.CreatedAt,
        issue.UpdatedAt
    );
}

public static class DbContextExtensions
{
    public static async Task AddActivityAsync(
        this AppDbContext db,
        string message,
        string actionType,
        int? issueId,
        int teamId,
        int? userId)
    {
        db.ActivityLogs.Add(new ActivityLog
        {
            Message = message,
            ActionType = actionType,
            IssueId = issueId,
            TeamId = teamId,
            UserId = userId
        });
        await Task.CompletedTask;
    }
}
