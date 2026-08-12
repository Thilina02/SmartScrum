using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartScrum.Api.Data;
using SmartScrum.Api.DTOs;
using SmartScrum.Api.Models;

namespace SmartScrum.Api.Services;

public class AuthService(AppDbContext db, IConfiguration config)
{
    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email.ToLowerInvariant(), ct);
        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return null;

        return BuildAuthResponse(user);
    }

    public async Task<(AuthResponse? Response, string? Error)> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return (null, "Email already registered");

        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            SystemRole = SystemRole.User
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(request.TeamName))
        {
            var team = new Team
            {
                Name = request.TeamName.Trim(),
                Description = $"Team created by {user.FullName}"
            };
            db.Teams.Add(team);
            await db.SaveChangesAsync(ct);

            db.TeamMembers.Add(new TeamMember
            {
                UserId = user.Id,
                TeamId = team.Id,
                Role = TeamRole.Lead
            });
            await db.SaveChangesAsync(ct);
        }

        return (BuildAuthResponse(user), null);
    }

    public async Task<UserDto?> GetUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        return user is null ? null : MapUser(user);
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var token = GenerateToken(user);
        return new AuthResponse(token, MapUser(user));
    }

    private string GenerateToken(User user)
    {
        var key = config["Jwt:Key"] ?? "SmartScrumDevSecretKey_ChangeInProduction_32chars!";
        var issuer = config["Jwt:Issuer"] ?? "SmartScrum";
        var audience = config["Jwt:Audience"] ?? "SmartScrumApp";

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.SystemRole.ToString())
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static UserDto MapUser(User user) => new(
        user.Id,
        user.Email,
        user.FullName,
        user.SystemRole.ToString(),
        user.IsActive,
        user.CreatedAt
    );
}
