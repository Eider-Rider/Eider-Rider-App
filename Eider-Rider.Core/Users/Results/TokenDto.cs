namespace Eider_Rider.Core.Users.Results;

public record TokenDto
{
    public required string AccessToken { get; init; }
    public required string RefreshToken { get; init; }
}