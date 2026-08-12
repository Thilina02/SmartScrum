namespace SmartScrum.Api.Models;

public enum IssueStatus
{
    Todo = 0,
    InProgress = 1,
    Done = 2
}

public enum SystemRole
{
    User = 0,
    Admin = 1
}

public enum TeamRole
{
    Viewer = 0,
    Member = 1,
    Lead = 2
}

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public SystemRole SystemRole { get; set; } = SystemRole.User;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TeamMember> TeamMemberships { get; set; } = [];
    public List<Issue> AssignedIssues { get; set; } = [];
}

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TeamMember> Members { get; set; } = [];
    public List<Issue> Issues { get; set; } = [];
    public List<Sprint> Sprints { get; set; } = [];
}

public class TeamMember
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;
    public TeamRole Role { get; set; } = TeamRole.Member;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

public class Issue
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? AcceptanceCriteria { get; set; }
    public IssueStatus Status { get; set; } = IssueStatus.Todo;
    public int? StoryPoints { get; set; }
    public List<string> Labels { get; set; } = [];
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;
    public int? SprintId { get; set; }
    public Sprint? Sprint { get; set; }
    public int? AssigneeId { get; set; }
    public User? Assignee { get; set; }
    public int CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Sprint
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;
    public List<Issue> Issues { get; set; } = [];
}

public class ActivityLog
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public int? IssueId { get; set; }
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;
    public int? UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
