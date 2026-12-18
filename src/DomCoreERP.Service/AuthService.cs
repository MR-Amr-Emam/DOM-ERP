using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Accounts;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class AuthService : IAuthService
{
    private readonly UserManager<User> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IActivityLogger _activityLogger;   

    public AuthService(
        UserManager<User> userManager,
        ITokenService tokenService,
        IUnitOfWork uow,
        ICurrentUserService currentUser
        ,IActivityLogger activityLogger)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _uow = uow;
        _currentUser = currentUser;
        _activityLogger = activityLogger;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var normalizedEmail = _userManager.NormalizeEmail(dto.Email);
        var user = await _userManager.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        
         if (user is null || !user.IsActive)
            throw new UnauthorizedException("Invalid email or password.");

        if (!await _userManager.CheckPasswordAsync(user, dto.Password))
            throw new UnauthorizedException("Invalid email or password.");

        // Reject login if user's company is inactive
        if (user.CompanyId.HasValue)
        {
            var company = await _uow.Repository<Company>().GetByIdAsync(user.CompanyId.Value);
            if (company is null || company.Status != CompanyStatus.Active)
            {
                _activityLogger.Log(
                    ActivityActions.LoginFailed,
                    ActivityEntityTypes.Auth,
                    user.Id,
                    $"Failed login attempt for '{user.Email}'",
                    companyId: user.CompanyId,
                    actorUserId: user.Id);
                
                await _uow.CompleteAsync();
                
                throw new UnauthorizedException("Company is inactive.");
            }
        }

        var roles = await _userManager.GetRolesAsync(user);

        var access = _tokenService.GenerateAccessToken(user, roles);
        //var refresh = _tokenService.GenerateRefreshToken(user.Id);              
        var refresh = _tokenService.GenerateRefreshTokenStateless(user, roles);
    

        //_uow.Repository<RefreshToken>().Add(refresh);

        // Tracked entity — SaveChanges will pick up this update
        user.LastLoginAt = DateTime.UtcNow;
        
        _activityLogger.Log(
    ActivityActions.Login,
    ActivityEntityTypes.Auth,
    user.Id,
    $"Successful login: {user.Email}",
    companyId: user.CompanyId,
    actorUserId: user.Id,
    actorRole: roles.FirstOrDefault());   

        await _uow.CompleteAsync();

        return new AuthResponseDto
        {
            AccessToken = access.Token,
            RefreshToken = refresh,
            AccessTokenExpiresAt = access.ExpiresAt,
            User = await BuildProfileAsync(user, roles),
        };
    }

   public AuthResponseDto Refresh(string refreshToken)
{

    if (string.IsNullOrEmpty(refreshToken))
        throw new UnauthorizedException("no Refresh Token");

    var principal = _tokenService.ValidateRefreshToken(refreshToken);

    if (principal is null)
        throw new UnauthorizedException("Invalid or expired refresh token.");

    var userId = principal.FindFirst(
        ClaimTypes.NameIdentifier
    )?.Value;


    if (string.IsNullOrEmpty(userId))
        throw new UnauthorizedException("Invalid refresh token.");


    var user = new User
    {
        Id = new Guid(userId),
        Email = principal.FindFirst(ClaimTypes.Email).Value,
        UserName = principal.FindFirst(ClaimTypes.Name).Value,
        CompanyId = Guid.TryParse(principal.FindFirst("companyId").Value, out var id)? id: new Guid(),
    };
    var roles = principal.FindAll(ClaimTypes.Role).Select(claim=>claim.Value).ToList();

    var newAccessToken = _tokenService.GenerateAccessToken(user, roles);
    var newRefreshToken = _tokenService.GenerateRefreshTokenStateless(user, roles);

    return new AuthResponseDto
    {
        AccessToken = newAccessToken.Token,
        RefreshToken = newRefreshToken
    };

    // var token = await _uow.Context.Set<RefreshToken>()
    //     .IgnoreQueryFilters()   // ← bypasses filters on RefreshToken AND the Included User
    //     .Include(r => r.User)
    //     .FirstOrDefaultAsync(r => r.Token == refreshToken);

    // // ── 1. Unknown token — don't reveal whether it ever existed ──
    // if (token is null)
    //     throw new UnauthorizedException("Invalid or expired refresh token.");

    // // ── 2. Revoked token — decide WHY it was revoked ──
    // if (token.RevokedAt is not null)
    // {
    //     // Only "rotated on refresh" means theft: the legitimate client
    //     // should never re-present a token that was already exchanged.
    //     if (token.RevokedReason == "Rotated on refresh")
    //     {
    //         // Possible theft — revoke everything still alive for this user
    //         var live = await _uow.Repository<RefreshToken>().GetAllByConditionAsync(
    //             criteria:r => r.UserId == token.UserId && r.RevokedAt == null);

    //         foreach (var t in live)
    //         {
    //             t.RevokedAt = DateTime.UtcNow;
    //             t.RevokedReason = "Token reuse detected — possible theft";
    //             _uow.Repository<RefreshToken>().Update(t);
    //         }

    //         await _uow.CompleteAsync();
    //         throw new UnauthorizedException(
    //             "Session revoked for security reasons. Please log in again.");
    //     }

    //     // Other revocations (logout, password change, deactivation, theft already handled)
    //     // → just 401. No chain-kill; there's nothing to kill that we didn't already kill.
    //     throw new UnauthorizedException("Invalid or expired refresh token.");
    // }

    // // ── 3. Expired token ──
    // if (token.IsExpired)
    //     throw new UnauthorizedException("Refresh token expired. Please log in again.");

    // // ── 4. User deactivated (belt + suspenders; deactivation also revokes tokens) ──
    // if (!token.User.IsActive)
    //     throw new UnauthorizedException("User is inactive.");

    // // ── 5. Rotation ──
    // var newRefresh = _tokenService.GenerateRefreshToken(token.UserId);
    // token.RevokedAt = DateTime.UtcNow;
    // token.ReplacedByToken = newRefresh.Token;
    // token.RevokedReason = "Rotated on refresh";

    // _uow.Repository<RefreshToken>().Add(newRefresh);
    // _uow.Repository<RefreshToken>().Update(token);

    // var roles = await _userManager.GetRolesAsync(token.User);
    // var access = _tokenService.GenerateAccessToken(token.User, roles);

    // await _uow.CompleteAsync();

    // return new AuthResponseDto
    // {
    //     AccessToken = access.Token,
    //     RefreshToken = newRefresh.Token,
    //     AccessTokenExpiresAt = access.ExpiresAt,
    //     User = await BuildProfileAsync(token.User, roles),
    // };
}

  public async Task LogoutAsync(string refreshToken)
{
    var token = await _uow.Context.Set<RefreshToken>()
        .IgnoreQueryFilters()
        .Include(r => r.User)
        .FirstOrDefaultAsync(r => r.Token == refreshToken);

    if (token is null || token.RevokedAt is not null)
        return; // idempotent — already revoked/unknown is OK

    token.RevokedAt = DateTime.UtcNow;
    token.RevokedReason = "Logout";
    _uow.Repository<RefreshToken>().Update(token);

    _activityLogger.Log(
        ActivityActions.Logout,
        ActivityEntityTypes.Auth,
        token.UserId,
        "User logged out",
        actorUserId: token.UserId,
        companyId: token.User.CompanyId);

    await _uow.CompleteAsync();
}

    public async Task<UserProfileDto> GetCurrentUserAsync()
    {
        if (_currentUser.UserId is null)
            throw new UnauthorizedException("Not authenticated.");

        var user = await _userManager.FindByIdAsync(_currentUser.UserId.Value.ToString());
        if (user is null)
            throw new UnauthorizedException("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return await BuildProfileAsync(user, roles);
    }

    private async Task<UserProfileDto> BuildProfileAsync(User user, IList<string> roles)
    {
        string? companyName = null;
        if (user.CompanyId.HasValue)
        {
            var company = await _uow.Repository<Company>().GetByIdAsync(user.CompanyId.Value, asNoTracking: true);
            companyName = company?.Name;
        }

        return new UserProfileDto
        {
            Id = user.Id,
            Email = user.Email!,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Role = roles.FirstOrDefault() ?? string.Empty,
            CompanyId = user.CompanyId,
            CompanyName = companyName,
            IsActive = user.IsActive,
            LastLoginAt = user.LastLoginAt,
        };
    }
    public async Task ChangePasswordAsync(ChangePasswordDto dto)
    {
        if (_currentUser.UserId is null)
            throw new UnauthorizedException("Not authenticated.");

        var user = await _userManager.FindByIdAsync(_currentUser.UserId.Value.ToString());
        if (user is null)
            throw new UnauthorizedException("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, dto.OldPassword, dto.NewPassword);
        if (!result.Succeeded)
            throw new ApiException(string.Join("; ", result.Errors.Select(e => e.Description)), 400);

        // Best practice: revoke all refresh tokens — user must re-login
        var tokens = await _uow.Repository<RefreshToken>().GetAllByConditionAsync(
            criteria: r => r.UserId == user.Id && r.RevokedAt == null);

        foreach (var t in tokens)
        {
            t.RevokedAt = DateTime.UtcNow;
            t.RevokedReason = "Password changed";
            _uow.Repository<RefreshToken>().Update(t);
        }
        
        _activityLogger.Log(
            ActivityActions.PasswordChanged,
            ActivityEntityTypes.Auth,
            user.Id,
            $"Password changed for {user.Email}",
            actorUserId: user.Id,companyId:user.CompanyId);
        
        await _uow.CompleteAsync();
    }
}