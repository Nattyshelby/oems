using System.Security.Claims;

namespace Oems.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id of the logged-in user, read from the JWT.</summary>
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? throw new InvalidOperationException("The token has no user id."));
}
