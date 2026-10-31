using System.Security.Claims;

namespace Eider_Rider.Core.Common.Abstractions;

public interface IAuthorizedUserProvider
{
    Guid GetCurrentUserId();
    IEnumerable<Claim>? GetCurrentUserClaims();
}