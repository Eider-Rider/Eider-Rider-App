using System.Security.Claims;
using Eider_Rider.Core.Common.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Eider_Rider.Core.Common.Internal;

public class AuthorizedUserProvider : IAuthorizedUserProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthorizedUserProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid GetCurrentUserId()
    {
        var currentUserId = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        return currentUserId is not null ? Guid.Parse(currentUserId) : throw new UnauthorizedAccessException();
    }

    public IEnumerable<Claim>? GetCurrentUserClaims()
    {
        return _httpContextAccessor.HttpContext?.User.Claims;
    }
}