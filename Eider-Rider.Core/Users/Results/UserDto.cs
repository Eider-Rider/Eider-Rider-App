namespace Eider_Rider.Core.Users.Results;

public record UserDto
{
    public required string Username { get; init; }
    public required string Email { get; init; }
}