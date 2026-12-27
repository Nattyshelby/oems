using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>Login for all three roles (US-01, US-10, US-17).</summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly OemsDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly IActivityLogger _log;

    public AuthController(OemsDbContext db, IJwtTokenService jwt, IActivityLogger log)
    {
        _db = db;
        _jwt = jwt;
        _log = log;
    }

    /// <summary>Authenticates a user and returns a JWT that contains the user's role.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        // [Required] validation: empty username or password -> 400 with messages (see InvalidModelStateResponseFactory in Program.cs)
        var username = request.Username.Trim();

        var user = await _db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == username);

        // Same message for unknown user and wrong password, so attackers cannot find valid usernames.
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new ErrorResponse { Error = "Invalid username or password." });

        if (!user.IsActive)
            return StatusCode(StatusCodes.Status403Forbidden,
                new ErrorResponse { Error = "This account has been deactivated. Contact the administrator." });

        var (token, expiresAt) = _jwt.CreateToken(user);
        await _log.LogAsync(user.UserId, "Login", details: $"{user.Role.RoleName} signed in");

        return Ok(new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            UserId = user.UserId,
            FullName = user.FullName,
            Role = user.Role.RoleName
        });
    }

    /// <summary>Returns the logged-in user (used by the front end to restore a session).</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.Include(u => u.Role).AsNoTracking().FirstOrDefaultAsync(u => u.UserId == id);
        if (user is null) return Unauthorized();

        return Ok(new { user.UserId, user.FullName, user.Username, user.UserCode, user.Email, Role = user.Role.RoleName });
    }
}
