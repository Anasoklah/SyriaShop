using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SyriaShop.Application;

namespace SyriaShop.Api;

public sealed class CurrentUser(HttpContext httpContext) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var claim = httpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)
                ?? httpContext.User.FindFirst(ClaimTypes.NameIdentifier);

            return Guid.TryParse(claim?.Value, out var userId) ? userId : Guid.Empty;
        }
    }

    public bool IsAdmin => httpContext.User.HasClaim(c => c.Type == ClaimTypes.Role && c.Value == "Admin");
}
