using System.Text.Json;
using SplitAndGo.API.Models;

namespace SplitAndGo.API.Services;

/// <summary>
/// Exchanges a Google authorization code for user profile info.
/// Does NOT depend on EF — pure HTTP calls to Google's OAuth endpoints.
/// </summary>
public class GoogleAuthService(IConfiguration config, IHttpClientFactory httpFactory)
{
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    private const string UserInfoEndpoint = "https://www.googleapis.com/oauth2/v3/userinfo";

    public record GoogleUserInfo(
        string Sub,
        string Email,
        string Name,
        string? Picture);

    // ── Step 1: exchange code → access_token ───────────────────────────────
    public async Task<GoogleUserInfo> ExchangeCodeAsync(string code)
    {
        var client = httpFactory.CreateClient("Google");

        var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"]          = code,
            ["client_id"]     = config["Google:ClientId"]!,
            ["client_secret"] = config["Google:ClientSecret"]!,
            ["redirect_uri"]  = config["Google:RedirectUri"]!,
            ["grant_type"]    = "authorization_code"
        });

        var tokenResponse = await client.PostAsync(TokenEndpoint, tokenRequest);
        tokenResponse.EnsureSuccessStatusCode();

        var tokenJson = await tokenResponse.Content.ReadAsStreamAsync();
        using var tokenDoc = await JsonDocument.ParseAsync(tokenJson);
        var accessToken = tokenDoc.RootElement.GetProperty("access_token").GetString()
            ?? throw new InvalidOperationException("Google did not return an access_token.");

        // ── Step 2: fetch user profile ─────────────────────────────────────
        var profileRequest = new HttpRequestMessage(HttpMethod.Get, UserInfoEndpoint);
        profileRequest.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        var profileResponse = await client.SendAsync(profileRequest);
        profileResponse.EnsureSuccessStatusCode();

        var profileJson = await profileResponse.Content.ReadAsStreamAsync();
        using var profileDoc = await JsonDocument.ParseAsync(profileJson);
        var root = profileDoc.RootElement;

        return new GoogleUserInfo(
            Sub: root.GetProperty("sub").GetString()!,
            Email: root.GetProperty("email").GetString()!,
            Name: root.TryGetProperty("name", out var n) ? n.GetString()! : "Unknown",
            Picture: root.TryGetProperty("picture", out var p) ? p.GetString() : null
        );
    }

    // ── Build Google authorization URL ─────────────────────────────────────
    public string BuildAuthorizationUrl(string state)
    {
        var clientId    = config["Google:ClientId"];
        var redirectUri = Uri.EscapeDataString(config["Google:RedirectUri"]!);
        var scope       = Uri.EscapeDataString("email profile");

        return $"https://accounts.google.com/o/oauth2/v2/auth"
             + $"?client_id={clientId}"
             + $"&redirect_uri={redirectUri}"
             + $"&response_type=code"
             + $"&scope={scope}"
             + $"&state={state}"
             + $"&access_type=offline"
             + $"&prompt=select_account";
    }
}
