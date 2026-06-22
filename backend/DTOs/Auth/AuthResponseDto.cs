namespace SplitAndGo.API.DTOs.Auth;

public class AuthResponseDto
{
    public required string AccessToken { get; set; }
    public required string RefreshToken { get; set; }
    public required UserInfoDto User { get; set; }
}

public class UserInfoDto
{
    public required string Id { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
    public required string Role { get; set; }
}
