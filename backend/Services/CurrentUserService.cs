using System.Security.Claims;
using SmartScrum.Api.Models;

namespace SmartScrum.Api.Services;

public interface ICurrentUserService
{
    int? UserId { get; }
    SystemRole? SystemRole { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
}

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public int? UserId
    {
        get
        {
            var id = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(id, out var userId) ? userId : null;
        }
    }

    public SystemRole? SystemRole
    {
        get
        {
            var role = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role);
            return Enum.TryParse<SystemRole>(role, out var systemRole) ? systemRole : null;
        }
    }

    public bool IsAuthenticated => UserId.HasValue;
    public bool IsAdmin => SystemRole == Models.SystemRole.Admin;
}
