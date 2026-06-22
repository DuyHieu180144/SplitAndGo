using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SplitAndGo.API.Data;
using SplitAndGo.API.DTOs.Auth;
using SplitAndGo.API.Models;
using SplitAndGo.API.Services;
using System.Security.Claims;

namespace SplitAndGo.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(
    GoogleAuthService googleAuth,
    TokenService tokenService,
    AppDbContext db) : ControllerBase
{
    // GET /api/v1/auth/google
    // Redirects the browser to Google's consent screen
    [HttpGet("google")]
    public IActionResult GoogleLogin()
    {
        var state = Guid.NewGuid().ToString("N");
        var url = googleAuth.BuildAuthorizationUrl(state);
        return Redirect(url);
    }

    // GET /api/v1/auth/google/callback?code=...
    // Google redirects here after user consents
    [HttpGet("google/callback")]
    public async Task<IActionResult> GoogleCallback([FromQuery] GoogleCallbackDto dto)
    {
        if (!string.IsNullOrEmpty(dto.Error))
            return Redirect($"{GetFrontendUrl()}/login?error=google_denied");

        GoogleAuthService.GoogleUserInfo profile;
        try
        {
            profile = await googleAuth.ExchangeCodeAsync(dto.Code);
        }
        catch
        {
            return Redirect($"{GetFrontendUrl()}/login?error=google_failed");
        }

        // Upsert user
        var user = await db.Users.FirstOrDefaultAsync(u => u.GoogleId == profile.Sub);
        if (user is null)
        {
            user = new User
            {
                GoogleId    = profile.Sub,
                Email       = profile.Email,
                DisplayName = profile.Name,
                AvatarUrl   = profile.Picture
            };
            db.Users.Add(user);
        }
        else
        {
            user.DisplayName = profile.Name;
            user.AvatarUrl   = profile.Picture;
            user.UpdatedAt   = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();

        var accessToken  = tokenService.CreateAccessToken(user);
        var refreshToken = await tokenService.CreateRefreshTokenAsync(user.Id);

        // Redirect to frontend with tokens in query string
        // (Frontend picks them up and stores in memory / httpOnly cookie)
        var redirect = $"{GetFrontendUrl()}/auth/callback"
                     + $"?accessToken={Uri.EscapeDataString(accessToken)}"
                     + $"&refreshToken={Uri.EscapeDataString(refreshToken)}";

        return Redirect(redirect);
    }

    // POST /api/v1/auth/refresh
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
    {
        // Decode the JWT to get userId without validating expiry
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        if (!handler.CanReadToken(dto.RefreshToken))
            return Unauthorized(new { status = 401, message = "Invalid token." });

        // We need userId — client must send it, or we embed it in refresh token itself.
        // Here we iterate over non-expired tokens to find by bcrypt (acceptable for low volume).
        // A better approach embeds userId in a separate field; for simplicity we accept userId from header.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Unauthorized(new { status = 401, message = "Missing user identity." });

        var storedToken = await tokenService.ValidateRefreshTokenAsync(userId, dto.RefreshToken);
        if (storedToken is null)
            return Unauthorized(new { status = 401, message = "Refresh token invalid or expired." });

        var user = await db.Users.FindAsync(userId);
        if (user is null || !user.IsActive)
            return Unauthorized(new { status = 401, message = "User not found." });

        // Rotate
        await tokenService.RevokeRefreshTokenAsync(storedToken);
        var newAccess  = tokenService.CreateAccessToken(user);
        var newRefresh = await tokenService.CreateRefreshTokenAsync(user.Id);

        return Ok(new { accessToken = newAccess, refreshToken = newRefresh });
    }

    // POST /api/v1/auth/logout
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var token = await tokenService.ValidateRefreshTokenAsync(userId, dto.RefreshToken);
        if (token is not null)
            await tokenService.RevokeRefreshTokenAsync(token);

        return NoContent();
    }

    private string GetFrontendUrl()
        => HttpContext.RequestServices
               .GetRequiredService<IConfiguration>()["Frontend:BaseUrl"] ?? "http://localhost:3000";
}
