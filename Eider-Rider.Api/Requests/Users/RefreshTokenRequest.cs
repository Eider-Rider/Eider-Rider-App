namespace Eider_Rider.Api.Requests.Users;

public record RefreshTokenRequest
{
    public required string RefreshToken { get; init; }
}