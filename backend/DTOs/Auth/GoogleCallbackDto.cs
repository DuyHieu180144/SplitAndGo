namespace SplitAndGo.API.DTOs.Auth;

public class GoogleCallbackDto
{
    public required string Code { get; set; }
    public string? State { get; set; }
    public string? Error { get; set; }
}
