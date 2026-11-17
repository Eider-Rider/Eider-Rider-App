namespace Eider_Rider.Api.Requests.Users;

public record RegisterRequest : LoginRequest
{
    public required string Username { get; init; }
    public required string PhoneNumber { get; init; }
}