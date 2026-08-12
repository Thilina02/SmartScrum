using Microsoft.EntityFrameworkCore;
using SmartScrum.Api.Data;
using SmartScrum.Api.DTOs;
using SmartScrum.Api.Models;

namespace SmartScrum.Api.Services;

public class TeamService(AppDbContext db, ICurrentUserService currentUser, AuthorizationService auth)
{
    public async Task<List<TeamDto>> GetUserTeamsAsync(CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue) return [];

        IQueryable<Team> query = db.Teams.Include(t => t.Members).ThenInclude(m => m.User);

        if (!currentUser.IsAdmin)
        {
            var userId = currentUser.UserId.Value;
            query = query.Where(t => t.Members.Any(m => m.UserId == userId));
        }

        var teams = await query.OrderBy(t => t.Name).ToListAsync(ct);
        return teams.Select(t => MapTeam(t, currentUser.UserId!.Value)).ToList();
    }

    public async Task<TeamDto?> GetTeamAsync(int teamId, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct)) return null;

        var team = await db.Teams
            .Include(t => t.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(t => t.Id == teamId, ct);

        return team is null ? null : MapTeam(team, currentUser.UserId!.Value);
    }

    public async Task<(TeamDto? Team, string? Error)> CreateTeamAsync(CreateTeamRequest request, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue) return (null, "Unauthorized");
        if (!currentUser.IsAdmin && request.CreateAsAdminOnly)
            return (null, "Only admins can create teams this way");

        var team = new Team
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim()
        };

        db.Teams.Add(team);
        await db.SaveChangesAsync(ct);

        db.TeamMembers.Add(new TeamMember
        {
            UserId = currentUser.UserId.Value,
            TeamId = team.Id,
            Role = TeamRole.Lead
        });
        await db.SaveChangesAsync(ct);

        await db.Entry(team).Collection(t => t.Members).Query().Include(m => m.User).LoadAsync(ct);
        return (MapTeam(team, currentUser.UserId.Value), null);
    }

    public async Task<List<TeamMemberDto>> GetMembersAsync(int teamId, CancellationToken ct = default)
    {
        if (!await auth.CanAccessTeamAsync(teamId, ct)) return [];

        return await db.TeamMembers
            .Where(m => m.TeamId == teamId)
            .Include(m => m.User)
            .OrderBy(m => m.User.FullName)
            .Select(m => new TeamMemberDto(
                m.Id,
                m.UserId,
                m.User.FullName,
                m.User.Email,
                m.Role.ToString(),
                m.JoinedAt))
            .ToListAsync(ct);
    }

    public async Task<(TeamMemberDto? Member, string? Error)> AddMemberAsync(int teamId, AddTeamMemberRequest request, CancellationToken ct = default)
    {
        if (!await auth.CanManageTeamAsync(teamId, ct))
            return (null, "Insufficient permissions");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email.ToLowerInvariant(), ct);
        if (user is null) return (null, "User not found");

        if (await db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == user.Id, ct))
            return (null, "User is already a team member");

        if (!Enum.TryParse<TeamRole>(request.Role, true, out var role))
            role = TeamRole.Member;

        if (role == TeamRole.Lead && !currentUser.IsAdmin)
        {
            var isLead = await db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == currentUser.UserId && m.Role == TeamRole.Lead, ct);
            if (!isLead) return (null, "Only team leads can assign lead role");
        }

        var member = new TeamMember
        {
            UserId = user.Id,
            TeamId = teamId,
            Role = role
        };

        db.TeamMembers.Add(member);
        await db.SaveChangesAsync(ct);

        return (new TeamMemberDto(member.Id, user.Id, user.FullName, user.Email, member.Role.ToString(), member.JoinedAt), null);
    }

    public async Task<(bool Success, string? Error)> UpdateMemberRoleAsync(int teamId, int memberId, UpdateTeamMemberRequest request, CancellationToken ct = default)
    {
        if (!await auth.CanManageTeamAsync(teamId, ct))
            return (false, "Insufficient permissions");

        var member = await db.TeamMembers.FirstOrDefaultAsync(m => m.Id == memberId && m.TeamId == teamId, ct);
        if (member is null) return (false, "Member not found");

        if (!Enum.TryParse<TeamRole>(request.Role, true, out var role))
            return (false, "Invalid role");

        member.Role = role;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RemoveMemberAsync(int teamId, int memberId, CancellationToken ct = default)
    {
        if (!await auth.CanManageTeamAsync(teamId, ct))
            return (false, "Insufficient permissions");

        var member = await db.TeamMembers.FirstOrDefaultAsync(m => m.Id == memberId && m.TeamId == teamId, ct);
        if (member is null) return (false, "Member not found");

        db.TeamMembers.Remove(member);
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    private static TeamDto MapTeam(Team team, int currentUserId)
    {
        var membership = team.Members.FirstOrDefault(m => m.UserId == currentUserId);
        return new TeamDto(
            team.Id,
            team.Name,
            team.Description,
            team.CreatedAt,
            team.Members.Count,
            membership?.Role.ToString()
        );
    }
}
