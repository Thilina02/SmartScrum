namespace SmartScrum.Api.DTOs;

public record LoginRequest(string Email, string Password);

public record RegisterRequest(string Email, string Password, string FullName, string? TeamName);

public record AuthResponse(string Token, UserDto User);

public record UserDto(
    int Id,
    string Email,
    string FullName,
    string SystemRole,
    bool IsActive,
    DateTime CreatedAt
);

public record TeamDto(
    int Id,
    string Name,
    string? Description,
    DateTime CreatedAt,
    int MemberCount,
    string? CurrentUserRole
);

public record TeamMemberDto(
    int Id,
    int UserId,
    string FullName,
    string Email,
    string Role,
    DateTime JoinedAt
);

public record CreateTeamRequest(string Name, string? Description, bool CreateAsAdminOnly = false);

public record AddTeamMemberRequest(string Email, string Role);

public record UpdateTeamMemberRequest(string Role);

public record AdminStatsDto(int TotalUsers, int TotalTeams, int TotalIssues, int TotalSprints, int ActiveUsers);

public record AdminUpdateUserRequest(string? FullName, string? SystemRole, bool? IsActive);

public record AdminCreateTeamRequest(string Name, string? Description, int? LeadUserId);

public record CreateSprintRequest(
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    bool IsActive,
    int TeamId
);

public record CreateIssueRequest(
    string Title,
    string? Description,
    int? SprintId,
    int? AssigneeId
);

public record UpdateIssueRequest(
    string? Title,
    string? Description,
    string? AcceptanceCriteria,
    string? Status,
    int? StoryPoints,
    List<string>? Labels,
    int? SprintId,
    int? AssigneeId
);

public record RefineIssueRequest(string Title, string? Description);

public record RefineIssueResponse(
    string Title,
    string Description,
    string AcceptanceCriteria
);

public record EstimateIssueResponse(
    int StoryPoints,
    List<string> Labels
);

public record SprintHealthRequest(int SprintId);

public record SprintHealthResponse(
    string Assessment,
    string RiskLevel,
    List<string> Recommendations
);

public record SprintSummaryDto(
    int Id,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    bool IsActive,
    int TodoCount,
    int InProgressCount,
    int DoneCount,
    int DaysRemaining
);

public record IssueDto(
    int Id,
    string Title,
    string Description,
    string? AcceptanceCriteria,
    string Status,
    int? StoryPoints,
    List<string> Labels,
    int? SprintId,
    int TeamId,
    int? AssigneeId,
    string? AssigneeName,
    int CreatedById,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record ActivityLogDto(
    int Id,
    string Message,
    string ActionType,
    int? IssueId,
    int TeamId,
    string? UserName,
    DateTime CreatedAt
);
