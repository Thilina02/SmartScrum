using Microsoft.EntityFrameworkCore;
using SmartScrum.Api.Data;
using SmartScrum.Api.DTOs;
using SmartScrum.Api.Models;

namespace SmartScrum.Api.Services;

public class AdminService(AppDbContext db, ICurrentUserService currentUser)
{
    private void EnsureAdmin()
    {
        if (!currentUser.IsAdmin)
            throw new UnauthorizedAccessException("Admin access required");
    }

    public async Task<AdminStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        EnsureAdmin();
        return new AdminStatsDto(
            await db.Users.CountAsync(ct),
            await db.Teams.CountAsync(ct),
            await db.Issues.CountAsync(ct),
            await db.Sprints.CountAsync(ct),
            await db.Users.CountAsync(u => u.IsActive, ct)
        );
    }

    public async Task<List<UserDto>> GetAllUsersAsync(CancellationToken ct = default)
    {
        EnsureAdmin();
        return await db.Users
            .OrderBy(u => u.FullName)
            .Select(u => new UserDto(u.Id, u.Email, u.FullName, u.SystemRole.ToString(), u.IsActive, u.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<(UserDto? User, string? Error)> UpdateUserAsync(int userId, AdminUpdateUserRequest request, CancellationToken ct = default)
    {
        EnsureAdmin();
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return (null, "User not found");

        if (request.FullName is not null) user.FullName = request.FullName.Trim();
        if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;
        if (request.SystemRole is not null && Enum.TryParse<SystemRole>(request.SystemRole, true, out var role))
            user.SystemRole = role;

        await db.SaveChangesAsync(ct);
        return (new UserDto(user.Id, user.Email, user.FullName, user.SystemRole.ToString(), user.IsActive, user.CreatedAt), null);
    }

    public async Task<List<TeamDto>> GetAllTeamsAsync(CancellationToken ct = default)
    {
        EnsureAdmin();
        var teams = await db.Teams
            .Include(t => t.Members)
            .OrderBy(t => t.Name)
            .ToListAsync(ct);

        return teams.Select(t => new TeamDto(t.Id, t.Name, t.Description, t.CreatedAt, t.Members.Count, null)).ToList();
    }

    public async Task<(TeamDto? Team, string? Error)> AdminCreateTeamAsync(AdminCreateTeamRequest request, CancellationToken ct = default)
    {
        EnsureAdmin();
        var team = new Team
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim()
        };

        db.Teams.Add(team);
        await db.SaveChangesAsync(ct);

        if (request.LeadUserId.HasValue)
        {
            var userExists = await db.Users.AnyAsync(u => u.Id == request.LeadUserId.Value, ct);
            if (userExists)
            {
                db.TeamMembers.Add(new TeamMember
                {
                    UserId = request.LeadUserId.Value,
                    TeamId = team.Id,
                    Role = TeamRole.Lead
                });
                await db.SaveChangesAsync(ct);
            }
        }

        return (new TeamDto(team.Id, team.Name, team.Description, team.CreatedAt, request.LeadUserId.HasValue ? 1 : 0, null), null);
    }

    public async Task<(SprintSummaryDto? Sprint, string? Error)> CreateSprintAsync(CreateSprintRequest request, CancellationToken ct = default)
    {
        EnsureAdmin();
        if (request.IsActive)
        {
            var activeSprints = await db.Sprints.Where(s => s.TeamId == request.TeamId && s.IsActive).ToListAsync(ct);
            foreach (var s in activeSprints) s.IsActive = false;
        }

        var sprint = new Sprint
        {
            Name = request.Name.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsActive = request.IsActive,
            TeamId = request.TeamId
        };

        db.Sprints.Add(sprint);
        await db.SaveChangesAsync(ct);

        return (new SprintSummaryDto(sprint.Id, sprint.Name, sprint.StartDate, sprint.EndDate, sprint.IsActive, 0, 0, 0, Math.Max(0, (sprint.EndDate.Date - DateTime.UtcNow.Date).Days)), null);
    }

    public async Task<(bool Success, string? Error)> DeleteTeamAsync(int teamId, CancellationToken ct = default)
    {
        EnsureAdmin();
        var team = await db.Teams.FindAsync([teamId], ct);
        if (team is null) return (false, "Team not found");

        db.Teams.Remove(team);
        await db.SaveChangesAsync(ct);
        return (true, null);
    }
}
