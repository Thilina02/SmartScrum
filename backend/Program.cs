using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartScrum.Api.Data;
using SmartScrum.Api.DTOs;
using SmartScrum.Api.Hubs;
using SmartScrum.Api.Models;
using SmartScrum.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var usePostgres = !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("PostgreSQL"));

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (usePostgres)
        options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSQL"));
    else
        options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=smartscrum.db");
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<AuthorizationService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TeamService>();
builder.Services.AddScoped<AdminService>();

builder.Services.AddHttpClient("Gemini", client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddScoped<IGeminiService, GeminiService>();
builder.Services.AddScoped<IssueService>();
builder.Services.AddScoped<SprintService>();
builder.Services.AddScoped<ActivityService>();
builder.Services.AddSingleton<IActivityNotifier, ActivityNotifier>();
builder.Services.AddSignalR();

var jwtKey = builder.Configuration["Jwt:Key"] ?? "SmartScrumDevSecretKey_ChangeInProduction_32chars!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "SmartScrum",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "SmartScrumApp",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(
                builder.Configuration["Cors:Origin"] ?? "http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await EnsureDatabaseAsync(db, app.Environment);
    await SeedDataAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

static int ParseTeamId(HttpContext ctx)
{
    if (ctx.Request.Headers.TryGetValue("X-Team-Id", out var header) && int.TryParse(header, out var teamId))
        return teamId;
    if (ctx.Request.Query.TryGetValue("teamId", out var query) && int.TryParse(query, out teamId))
        return teamId;
    return 0;
}

// Auth (public)
app.MapPost("/api/auth/login", async (LoginRequest request, AuthService auth, CancellationToken ct) =>
{
    var result = await auth.LoginAsync(request, ct);
    return result is null ? Results.Unauthorized() : Results.Ok(result);
});

app.MapPost("/api/auth/register", async (RegisterRequest request, AuthService auth, CancellationToken ct) =>
{
    var (response, error) = await auth.RegisterAsync(request, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.Ok(response);
});

app.MapGet("/api/auth/me", async (AuthService auth, ICurrentUserService currentUser, CancellationToken ct) =>
{
    if (!currentUser.UserId.HasValue) return Results.Unauthorized();
    var user = await auth.GetUserAsync(currentUser.UserId.Value, ct);
    return user is null ? Results.Unauthorized() : Results.Ok(user);
}).RequireAuthorization();

// Teams
app.MapGet("/api/teams", async (TeamService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetUserTeamsAsync(ct))).RequireAuthorization();

app.MapGet("/api/teams/{teamId:int}", async (int teamId, TeamService svc, CancellationToken ct) =>
{
    var team = await svc.GetTeamAsync(teamId, ct);
    return team is null ? Results.NotFound() : Results.Ok(team);
}).RequireAuthorization();

app.MapPost("/api/teams", async (CreateTeamRequest request, TeamService svc, CancellationToken ct) =>
{
    var (team, error) = await svc.CreateTeamAsync(request, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.Created($"/api/teams/{team!.Id}", team);
}).RequireAuthorization();

app.MapGet("/api/teams/{teamId:int}/members", async (int teamId, TeamService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetMembersAsync(teamId, ct))).RequireAuthorization();

app.MapPost("/api/teams/{teamId:int}/members", async (int teamId, AddTeamMemberRequest request, TeamService svc, CancellationToken ct) =>
{
    var (member, error) = await svc.AddMemberAsync(teamId, request, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.Ok(member);
}).RequireAuthorization();

app.MapPut("/api/teams/{teamId:int}/members/{memberId:int}", async (int teamId, int memberId, UpdateTeamMemberRequest request, TeamService svc, CancellationToken ct) =>
{
    var (success, error) = await svc.UpdateMemberRoleAsync(teamId, memberId, request, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.NoContent();
}).RequireAuthorization();

app.MapDelete("/api/teams/{teamId:int}/members/{memberId:int}", async (int teamId, int memberId, TeamService svc, CancellationToken ct) =>
{
    var (success, error) = await svc.RemoveMemberAsync(teamId, memberId, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.NoContent();
}).RequireAuthorization();

// Issues (team-scoped)
app.MapGet("/api/issues", async (HttpContext ctx, IssueService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    return Results.Ok(await svc.GetAllAsync(teamId, ct));
}).RequireAuthorization();

app.MapGet("/api/issues/{id:int}", async (int id, HttpContext ctx, IssueService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    var issue = await svc.GetByIdAsync(id, teamId, ct);
    return issue is null ? Results.NotFound() : Results.Ok(issue);
}).RequireAuthorization();

app.MapPost("/api/issues", async (CreateIssueRequest request, HttpContext ctx, IssueService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    var (issue, error) = await svc.CreateAsync(teamId, request, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.Created($"/api/issues/{issue!.Id}", issue);
}).RequireAuthorization();

app.MapPut("/api/issues/{id:int}", async (int id, UpdateIssueRequest request, HttpContext ctx, IssueService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    var (issue, error) = await svc.UpdateAsync(id, teamId, request, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.Ok(issue);
}).RequireAuthorization();

app.MapDelete("/api/issues/{id:int}", async (int id, HttpContext ctx, IssueService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    var (success, error) = await svc.DeleteAsync(id, teamId, ct);
    return error is not null ? Results.BadRequest(new { error }) : Results.NoContent();
}).RequireAuthorization();

// AI endpoints
app.MapPost("/api/ai/refine", async (RefineIssueRequest request, IssueService svc, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await svc.RefineAsync(request, ct));
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: 503);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("AI service unavailable", statusCode: 502);
    }
}).RequireAuthorization();

app.MapPost("/api/ai/estimate/{id:int}", async (int id, HttpContext ctx, IssueService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    try
    {
        var (response, error) = await svc.EstimateAsync(id, teamId, ct);
        return error is not null ? Results.BadRequest(new { error }) : Results.Ok(response);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: 503);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("AI service unavailable", statusCode: 502);
    }
}).RequireAuthorization();

// Sprints
app.MapGet("/api/sprints", async (HttpContext ctx, SprintService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    return Results.Ok(await svc.GetAllAsync(teamId, ct));
}).RequireAuthorization();

app.MapGet("/api/sprints/active", async (HttpContext ctx, SprintService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    var sprint = await svc.GetActiveAsync(teamId, ct);
    return sprint is null ? Results.NotFound() : Results.Ok(sprint);
}).RequireAuthorization();

app.MapPost("/api/ai/sprint-health/{sprintId:int}", async (int sprintId, HttpContext ctx, SprintService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    try
    {
        return Results.Ok(await svc.GetHealthAsync(sprintId, teamId, ct));
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: 503);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("AI service unavailable", statusCode: 502);
    }
}).RequireAuthorization();

// Activity
app.MapGet("/api/activity", async (HttpContext ctx, ActivityService svc, CancellationToken ct) =>
{
    var teamId = ParseTeamId(ctx);
    if (teamId <= 0) return Results.BadRequest(new { error = "X-Team-Id header required" });
    return Results.Ok(await svc.GetRecentAsync(teamId, 50, ct));
}).RequireAuthorization();

// Admin
app.MapGet("/api/admin/stats", async (AdminService svc, CancellationToken ct) =>
{
    try { return Results.Ok(await svc.GetStatsAsync(ct)); }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
}).RequireAuthorization();

app.MapGet("/api/admin/users", async (AdminService svc, CancellationToken ct) =>
{
    try { return Results.Ok(await svc.GetAllUsersAsync(ct)); }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
}).RequireAuthorization();

app.MapPut("/api/admin/users/{userId:int}", async (int userId, AdminUpdateUserRequest request, AdminService svc, CancellationToken ct) =>
{
    try
    {
        var (user, error) = await svc.UpdateUserAsync(userId, request, ct);
        return error is not null ? Results.BadRequest(new { error }) : Results.Ok(user);
    }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
}).RequireAuthorization();

app.MapGet("/api/admin/teams", async (AdminService svc, CancellationToken ct) =>
{
    try { return Results.Ok(await svc.GetAllTeamsAsync(ct)); }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
}).RequireAuthorization();

app.MapPost("/api/admin/teams", async (AdminCreateTeamRequest request, AdminService svc, CancellationToken ct) =>
{
    try
    {
        var (team, error) = await svc.AdminCreateTeamAsync(request, ct);
        return error is not null ? Results.BadRequest(new { error }) : Results.Created($"/api/admin/teams/{team!.Id}", team);
    }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
}).RequireAuthorization();

app.MapDelete("/api/admin/teams/{teamId:int}", async (int teamId, AdminService svc, CancellationToken ct) =>
{
    try
    {
        var (success, error) = await svc.DeleteTeamAsync(teamId, ct);
        return error is not null ? Results.BadRequest(new { error }) : Results.NoContent();
    }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
}).RequireAuthorization();

app.MapPost("/api/admin/sprints", async (CreateSprintRequest request, AdminService svc, CancellationToken ct) =>
{
    try
    {
        var (sprint, error) = await svc.CreateSprintAsync(request, ct);
        return error is not null ? Results.BadRequest(new { error }) : Results.Ok(sprint);
    }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
}).RequireAuthorization();

app.MapHub<ActivityHub>("/hubs/activity");

app.Run();

static async Task EnsureDatabaseAsync(AppDbContext db, IWebHostEnvironment env)
{
    var resetDb = string.Equals(Environment.GetEnvironmentVariable("SMARTSCRUM_RESET_DB"), "true", StringComparison.OrdinalIgnoreCase);

    if (resetDb && env.IsDevelopment())
    {
        await db.Database.EnsureDeletedAsync();
    }

    await db.Database.EnsureCreatedAsync();

    if (!resetDb)
    {
        try
        {
            _ = await db.Users.AnyAsync();
        }
        catch
        {
            if (env.IsDevelopment())
            {
                await db.Database.EnsureDeletedAsync();
                await db.Database.EnsureCreatedAsync();
            }
        }
    }
}

static async Task SeedDataAsync(AppDbContext db)
{
    if (await db.Users.AnyAsync()) return;

    var admin = new User
    {
        Email = "admin@smartscrum.com",
        FullName = "System Admin",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
        SystemRole = SystemRole.Admin
    };

    var alice = new User
    {
        Email = "alice@smartscrum.com",
        FullName = "Alice Johnson",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Member123!"),
        SystemRole = SystemRole.User
    };

    var bob = new User
    {
        Email = "bob@smartscrum.com",
        FullName = "Bob Smith",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Member123!"),
        SystemRole = SystemRole.User
    };

    var carol = new User
    {
        Email = "carol@smartscrum.com",
        FullName = "Carol Davis",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Member123!"),
        SystemRole = SystemRole.User
    };

    db.Users.AddRange(admin, alice, bob, carol);
    await db.SaveChangesAsync();

    var frontendTeam = new Team { Name = "Frontend Team", Description = "UI and UX development" };
    var backendTeam = new Team { Name = "Backend Team", Description = "API and infrastructure" };
    db.Teams.AddRange(frontendTeam, backendTeam);
    await db.SaveChangesAsync();

    db.TeamMembers.AddRange(
        new TeamMember { UserId = alice.Id, TeamId = frontendTeam.Id, Role = TeamRole.Lead },
        new TeamMember { UserId = bob.Id, TeamId = frontendTeam.Id, Role = TeamRole.Member },
        new TeamMember { UserId = carol.Id, TeamId = backendTeam.Id, Role = TeamRole.Lead },
        new TeamMember { UserId = bob.Id, TeamId = backendTeam.Id, Role = TeamRole.Member }
    );
    await db.SaveChangesAsync();

    var frontendSprint = new Sprint
    {
        Name = "Sprint 1 - MVP Launch",
        StartDate = DateTime.UtcNow.AddDays(-7),
        EndDate = DateTime.UtcNow.AddDays(7),
        IsActive = true,
        TeamId = frontendTeam.Id
    };

    var backendSprint = new Sprint
    {
        Name = "Sprint 1 - API Foundation",
        StartDate = DateTime.UtcNow.AddDays(-7),
        EndDate = DateTime.UtcNow.AddDays(7),
        IsActive = true,
        TeamId = backendTeam.Id
    };

    db.Sprints.AddRange(frontendSprint, backendSprint);
    await db.SaveChangesAsync();

    db.Issues.AddRange(
        new Issue
        {
            Title = "Design Kanban board UI",
            Description = "Create drag-and-drop board with Todo, In Progress, Done columns.",
            Status = IssueStatus.InProgress,
            StoryPoints = 3,
            Labels = ["#frontend", "#ui"],
            SprintId = frontendSprint.Id,
            TeamId = frontendTeam.Id,
            AssigneeId = alice.Id,
            CreatedById = alice.Id
        },
        new Issue
        {
            Title = "Implement issue modal",
            Description = "Build create/edit modal with AI refine integration.",
            Status = IssueStatus.Todo,
            StoryPoints = 5,
            Labels = ["#frontend", "#ui"],
            SprintId = frontendSprint.Id,
            TeamId = frontendTeam.Id,
            AssigneeId = bob.Id,
            CreatedById = alice.Id
        },
        new Issue
        {
            Title = "Implement user authentication",
            Description = "Add login and registration with JWT tokens and RBAC.",
            Status = IssueStatus.Done,
            StoryPoints = 8,
            Labels = ["#backend", "#security"],
            SprintId = backendSprint.Id,
            TeamId = backendTeam.Id,
            AssigneeId = carol.Id,
            CreatedById = carol.Id
        },
        new Issue
        {
            Title = "Set up PostgreSQL database",
            Description = "Configure Supabase PostgreSQL with EF Core.",
            Status = IssueStatus.InProgress,
            StoryPoints = 3,
            Labels = ["#database", "#devops"],
            SprintId = backendSprint.Id,
            TeamId = backendTeam.Id,
            AssigneeId = bob.Id,
            CreatedById = carol.Id
        }
    );

    db.ActivityLogs.AddRange(
        new ActivityLog { Message = "Welcome to SmartScrum AI! Demo data seeded.", ActionType = "system", TeamId = frontendTeam.Id, UserId = admin.Id },
        new ActivityLog { Message = "Backend team sprint started.", ActionType = "system", TeamId = backendTeam.Id, UserId = admin.Id }
    );

    await db.SaveChangesAsync();
}
