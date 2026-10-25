namespace Eider_Rider.Core.Common.Abstractions;

public interface IAuthorizedUserProvider
{
    Guid GetCurrentUserId();
    IEnumerable<string> GetCurrentUserClaims();
}