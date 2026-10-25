using Eider_Rider.Core.Common.Abstractions;

namespace Eider_Rider.Core.Common.Internal;

public class AuthorizedUserProvider : IAuthorizedUserProvider
{
    public Guid GetCurrentUserId()
    {
        throw new NotImplementedException();
    }

    public IEnumerable<string> GetCurrentUserClaims()
    {
        throw new NotImplementedException();
    }
}