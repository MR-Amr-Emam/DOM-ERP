using System.Security.Claims;

using DomCoreERP.Core.Entities;

namespace DomCoreERP.Core.Services;

public class AccessTokenResult
{
    public string Token { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
}

public interface ITokenService
{
    AccessTokenResult GenerateAccessToken(User user, IList<string> roles);
    RefreshToken GenerateRefreshToken(Guid userId);
    string GenerateRefreshTokenStateless(User user, IList<string> roles);
    ClaimsPrincipal? ValidateRefreshToken(string token);
}