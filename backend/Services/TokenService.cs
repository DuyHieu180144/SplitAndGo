using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SplitAndGo.API.Data;
using SplitAndGo.API.Models;

namespace SplitAndGo.API.Services;

public class TokenService(IConfiguration config, AppDbContext db)
{
    private readonly JwtSecurityTokenHandler _handler = new();

    // ── Access Token ────────────────────────────────────────────────────────
    public string CreateAccessToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds);

        return _handler.WriteToken(token);
    }

    // ── Refresh Token ───────────────────────────────────────────────────────
    public async Task<string> CreateRefreshTokenAsync(string userId)
    {
        // Generate a random token
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var hash = BCrypt.Net.BCrypt.HashPassword(rawToken);

        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = hash,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync();

        return rawToken;
    }

    // ── Validate & Rotate ───────────────────────────────────────────────────
    /// <summary>
    /// Validates a raw refresh token for the given user.
    /// Returns the matching RefreshToken entity if valid, null otherwise.
    /// </summary>
    public async Task<RefreshToken?> ValidateRefreshTokenAsync(string userId, string rawToken)
    {
        var tokens = await db.RefreshTokens
            .Where(rt => rt.UserId == userId
                      && rt.RevokedAt == null
                      && rt.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();

        return tokens.FirstOrDefault(rt => BCrypt.Net.BCrypt.Verify(rawToken, rt.TokenHash));
    }

    public async Task RevokeRefreshTokenAsync(RefreshToken token)
    {
        token.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }
}
