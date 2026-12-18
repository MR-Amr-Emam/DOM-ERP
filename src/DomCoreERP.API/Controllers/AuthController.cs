using DomCoreERP.Core.DTOS.Accounts;
using DomCoreERP.Core.Services;
using DomCoreERP.Service;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var tokens = await _auth.LoginAsync(dto);
        Response.Cookies.Append("refreshToken", tokens.RefreshToken,
        new CookieOptions
        {
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(1),
            Path = "/api/auth/refresh"
        });
        return Ok(tokens);
    } 

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh()
    {
        var refreshCookie = Request.Cookies["refreshToken"];
        var tokens = _auth.Refresh(refreshCookie);

        Response.Cookies.Append("refreshToken", tokens.RefreshToken,
        new CookieOptions
        {
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(1),
            Path = "api/auth/refresh"
        });
        return Ok(tokens);
    }
    

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto dto)
    {
        Response.Cookies.Delete("refreshToken", new CookieOptions
        {
            Path = "api/auth/refresh",
            Secure = false,
            HttpOnly = true,
            SameSite = SameSiteMode.Strict
        });
        await _auth.LogoutAsync(dto.RefreshToken);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me() => Ok(await _auth.GetCurrentUserAsync());
    
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await _auth.ChangePasswordAsync(dto);
        return NoContent();
    }
}