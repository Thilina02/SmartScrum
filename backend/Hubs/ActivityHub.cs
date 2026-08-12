using Microsoft.AspNetCore.SignalR;

namespace SmartScrum.Api.Hubs;

public class ActivityHub : Hub
{
    public async Task JoinTeam(int teamId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, TeamGroup(teamId));
    }

    public async Task LeaveTeam(int teamId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TeamGroup(teamId));
    }

    public static string TeamGroup(int teamId) => $"team-{teamId}";
}

public interface IActivityNotifier
{
    Task NotifyActivityAsync(int teamId, string message, string actionType, int? issueId);
    Task NotifyIssueUpdatedAsync(int teamId, int issueId);
}

public class ActivityNotifier(IHubContext<ActivityHub> hubContext) : IActivityNotifier
{
    public async Task NotifyActivityAsync(int teamId, string message, string actionType, int? issueId)
    {
        await hubContext.Clients.Group(ActivityHub.TeamGroup(teamId)).SendAsync("ActivityReceived", new
        {
            message,
            actionType,
            issueId,
            teamId,
            createdAt = DateTime.UtcNow
        });
    }

    public async Task NotifyIssueUpdatedAsync(int teamId, int issueId)
    {
        await hubContext.Clients.Group(ActivityHub.TeamGroup(teamId)).SendAsync("IssueUpdated", issueId);
    }
}
