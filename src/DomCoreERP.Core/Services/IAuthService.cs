using DomCoreERP.Core.DTOS.Accounts;

namespace DomCoreERP.Core.Services;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    AuthResponseDto Refresh(string refreshToken);
    Task LogoutAsync(string refreshToken);
    Task<UserProfileDto> GetCurrentUserAsync();
    Task ChangePasswordAsync(ChangePasswordDto dto);
}   