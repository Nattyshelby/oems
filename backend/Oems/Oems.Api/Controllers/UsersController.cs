using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oems.Api.Dtos;
using Oems.Api.Extensions;
using Oems.Api.Services;

namespace Oems.Api.Controllers;

/// <summary>User account and role administration (US-18, US-19). Administrators only.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = "Administrator")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users) => _users = users;

    /// <summary>List users, newest data first by name. Optional search, role and active filters.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserDto>>> List(
        [FromQuery] string? search, [FromQuery] string? role, [FromQuery] bool? isActive,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await _users.ListAsync(search, role, isActive, page, pageSize));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> Get(int id) => Ok(await _users.GetAsync(id));

    /// <summary>Register a new account with the selected role.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest request)
    {
        var created = await _users.CreateAsync(request, User.GetUserId());
        return CreatedAtAction(nameof(Get), new { id = created.UserId }, created);
    }

    /// <summary>Update name, user code, email and (optionally) password. The username cannot change.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Update(int id, [FromBody] UpdateUserRequest request)
        => Ok(await _users.UpdateAsync(id, request, User.GetUserId()));

    /// <summary>Assign Student, Instructor or Administrator. Takes effect on the user's next request.</summary>
    [HttpPut("{id:int}/role")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> ChangeRole(int id, [FromBody] ChangeRoleRequest request)
        => Ok(await _users.ChangeRoleAsync(id, request.Role, User.GetUserId()));

    /// <summary>Block the account from logging in and from using protected endpoints.</summary>
    [HttpPut("{id:int}/deactivate")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Deactivate(int id)
        => Ok(await _users.SetActiveAsync(id, false, User.GetUserId()));

    [HttpPut("{id:int}/activate")]
    public async Task<ActionResult<UserDto>> Activate(int id)
        => Ok(await _users.SetActiveAsync(id, true, User.GetUserId()));
}
