using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SyriaShop.Application;

namespace SyriaShop.Api;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var claim = httpContextAccessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)
                ?? httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier);

            return Guid.TryParse(claim?.Value, out var userId) ? userId : Guid.Empty;
        }
    }

    public bool IsAdmin => httpContextAccessor.HttpContext?.User
        .HasClaim(c => c.Type == ClaimTypes.Role && c.Value == "Admin") ?? false;
}
