namespace DomCoreERP.Core.DTOS.Accounts;

public class AuthResponseDto
{
    public string AccessToken { get; set; } = null!;
    public string RefreshToken { get; set; } = null!;
    public DateTime AccessTokenExpiresAt { get; set; }
    public UserProfileDto User { get; set; } = null!;
}