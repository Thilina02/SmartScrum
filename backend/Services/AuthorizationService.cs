using Microsoft.EntityFrameworkCore;
using SmartScrum.Api.Data;
using SmartScrum.Api.Models;

namespace SmartScrum.Api.Services;

public class AuthorizationService(AppDbContext db, ICurrentUserService currentUser)
{
    public async Task<TeamMember?> GetMembershipAsync(int teamId, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue) return null;
        if (currentUser.IsAdmin) return new TeamMember { Role = TeamRole.Lead, TeamId = teamId, UserId = currentUser.UserId.Value };

        return await db.TeamMembers
            .FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == currentUser.UserId, ct);
    }

    public async Task<bool> CanAccessTeamAsync(int teamId, CancellationToken ct = default)
    {
        if (currentUser.IsAdmin) return true;
        return await GetMembershipAsync(teamId, ct) is not null;
    }

    public async Task<bool> CanManageTeamAsync(int teamId, CancellationToken ct = default)
    {
        if (currentUser.IsAdmin) return true;
        var membership = await GetMembershipAsync(teamId, ct);
        return membership?.Role is TeamRole.Lead;
    }

    public async Task<bool> CanWriteIssuesAsync(int teamId, CancellationToken ct = default)
    {
        if (currentUser.IsAdmin) return true;
        var membership = await GetMembershipAsync(teamId, ct);
        return membership?.Role is TeamRole.Lead or TeamRole.Member;
    }

    public async Task<bool> CanModifyIssueAsync(Issue issue, CancellationToken ct = default)
    {
        if (currentUser.IsAdmin) return true;
        var membership = await GetMembershipAsync(issue.TeamId, ct);
        if (membership is null) return false;
        if (membership.Role is TeamRole.Lead) return true;
        if (membership.Role is TeamRole.Viewer) return false;
        return issue.AssigneeId is null || issue.AssigneeId == currentUser.UserId || issue.CreatedById == currentUser.UserId;
    }

    public async Task<bool> CanDeleteIssueAsync(Issue issue, CancellationToken ct = default)
    {
        if (currentUser.IsAdmin) return true;
        var membership = await GetMembershipAsync(issue.TeamId, ct);
        if (membership is null) return false;
        if (membership.Role is TeamRole.Lead) return true;
        return issue.CreatedById == currentUser.UserId;
    }
}
