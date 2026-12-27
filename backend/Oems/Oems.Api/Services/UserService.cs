using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;
using Oems.Api.Models;

namespace Oems.Api.Services;

public interface IUserService
{
    Task<PagedResult<UserDto>> ListAsync(string? search, string? role, bool? isActive, int page, int pageSize);
    Task<UserDto> GetAsync(int id);
    Task<UserDto> CreateAsync(CreateUserRequest request, int actorId);
    Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, int actorId);
    Task<UserDto> ChangeRoleAsync(int id, string roleName, int actorId);
    Task<UserDto> SetActiveAsync(int id, bool active, int actorId);
}

/// <summary>Business rules for user accounts (US-18) and roles (US-19).</summary>
public class UserService : IUserService
{
    private readonly OemsDbContext _db;
    private readonly IActivityLogger _log;

    public UserService(OemsDbContext db, IActivityLogger log)
    {
        _db = db;
        _log = log;
    }

    public async Task<PagedResult<UserDto>> ListAsync(string? search, string? role, bool? isActive, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Users.AsNoTracking().Include(u => u.Role).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u => u.Username.Contains(s) || u.FullName.Contains(s) ||
                                     u.UserCode.Contains(s) || u.Email.Contains(s));
        }
        if (!string.IsNullOrWhiteSpace(role)) query = query.Where(u => u.Role.RoleName == role);
        if (isActive.HasValue) query = query.Where(u => u.IsActive == isActive.Value);

        var total = await query.CountAsync();
        var users = await query.OrderBy(u => u.FullName).ThenBy(u => u.UserId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<UserDto>
        {
            Items = users.Select(ToDto).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<UserDto> GetAsync(int id) => ToDto(await FindAsync(id, track: false));

    public async Task<UserDto> CreateAsync(CreateUserRequest r, int actorId)
    {
        var username = r.Username.Trim();
        var code = r.UserCode.Trim();
        var email = r.Email.Trim();

        ValidatePassword(r.Password);
        var role = await FindRoleAsync(r.Role);
        await EnsureUniqueAsync(null, username, code, email);

        var user = new User
        {
            Username = username,
            UserCode = code,
            FullName = r.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password),
            RoleId = role.RoleId,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        await SaveAsync();

        await _log.LogAsync(actorId, "AccountCreated", details: $"Created {username} ({role.RoleName})");
        return ToDto(user);
    }

    public async Task<UserDto> UpdateAsync(int id, UpdateUserRequest r, int actorId)
    {
        var user = await FindAsync(id, track: true);
        var code = r.UserCode.Trim();
        var email = r.Email.Trim();

        await EnsureUniqueAsync(id, null, code, email);

        user.UserCode = code;
        user.FullName = r.FullName.Trim();
        user.Email = email;
        if (!string.IsNullOrEmpty(r.Password))
        {
            ValidatePassword(r.Password);
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password);
        }
        await SaveAsync();

        await _log.LogAsync(actorId, "AccountUpdated", details: $"Updated {user.Username}");
        return ToDto(user);
    }

    public async Task<UserDto> ChangeRoleAsync(int id, string roleName, int actorId)
    {
        var user = await FindAsync(id, track: true);
        var role = await FindRoleAsync(roleName);

        if (user.RoleId == role.RoleId) return ToDto(user); // nothing to change

        // Stops the last administrator from locking everyone out of the admin pages.
        if (user.UserId == actorId)
            throw new ApiException(StatusCodes.Status409Conflict, "You cannot change your own role.");

        var oldRole = user.Role.RoleName;
        user.RoleId = role.RoleId;
        user.Role = role;
        await SaveAsync();

        await _log.LogAsync(actorId, "RoleChanged", details: $"{user.Username}: {oldRole} -> {role.RoleName}");
        return ToDto(user);
    }

    public async Task<UserDto> SetActiveAsync(int id, bool active, int actorId)
    {
        var user = await FindAsync(id, track: true);
        if (user.IsActive == active) return ToDto(user); // already in that state

        if (!active && user.UserId == actorId)
            throw new ApiException(StatusCodes.Status409Conflict, "You cannot deactivate your own account.");

        user.IsActive = active;
        await SaveAsync();

        await _log.LogAsync(actorId, active ? "AccountUpdated" : "AccountDeactivated",
            details: active ? $"Reactivated {user.Username}" : $"Deactivated {user.Username}");
        return ToDto(user);
    }

    // ---------------------------------------------------------------- helpers

    private async Task<User> FindAsync(int id, bool track)
    {
        var query = _db.Users.Include(u => u.Role).AsQueryable();
        if (!track) query = query.AsNoTracking();
        return await query.FirstOrDefaultAsync(u => u.UserId == id)
               ?? throw new ApiException(StatusCodes.Status404NotFound, "User not found.");
    }

    private async Task<Role> FindRoleAsync(string name)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == name.Trim());
        return role ?? throw new ApiException(StatusCodes.Status400BadRequest,
            "Role must be Student, Instructor or Administrator.");
    }

    private static void ValidatePassword(string password)
    {
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new ApiException(StatusCodes.Status400BadRequest, "Validation failed.",
                new List<string> { "Password must contain at least one letter and one digit." });
    }

    /// <summary>Username, user code and email must each be unique (409 with one message per clash).</summary>
    private async Task EnsureUniqueAsync(int? excludeId, string? username, string code, string email)
    {
        var clashes = await _db.Users
            .Where(u => u.UserId != excludeId &&
                        ((username != null && u.Username == username) || u.UserCode == code || u.Email == email))
            .Select(u => new { u.Username, u.UserCode, u.Email })
            .ToListAsync();

        var details = new List<string>();
        if (username != null && clashes.Any(c => string.Equals(c.Username, username, StringComparison.OrdinalIgnoreCase)))
            details.Add("This username is already taken.");
        if (clashes.Any(c => string.Equals(c.UserCode, code, StringComparison.OrdinalIgnoreCase)))
            details.Add("This user code is already registered.");
        if (clashes.Any(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)))
            details.Add("This email address is already registered.");

        if (details.Count > 0)
            throw new ApiException(StatusCodes.Status409Conflict, "The account could not be saved.", details);
    }

    // The database also has unique constraints. If two requests race, the second one lands here.
    private async Task SaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new ApiException(StatusCodes.Status409Conflict,
                "The account could not be saved. The username, user code or email may already be in use.");
        }
    }

    private static UserDto ToDto(User u) => new()
    {
        UserId = u.UserId,
        Username = u.Username,
        UserCode = u.UserCode,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role.RoleName,
        IsActive = u.IsActive,
        CreatedAt = u.CreatedAt
    };
}
