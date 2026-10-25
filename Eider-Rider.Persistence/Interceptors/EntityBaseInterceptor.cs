using System.Security.Claims;
using Eider_Rider.Persistence.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Eider_Rider.Persistence.Interceptors;

public class EntityBaseInterceptor : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    
    public EntityBaseInterceptor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var dbContext = (EiderRiderDbContext?) eventData.Context;

        if (dbContext is null)
        {
            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
        
        var entries = dbContext.ChangeTracker.Entries<EntityBase>().ToList();
        
        if (!entries.Any())
        {
            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        foreach (var entry in entries)
        {
            var now = DateTime.UtcNow;
            
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
            }
            
            var userId = await GetAuthorizedUserIdentifier();
            if (userId.HasValue)
            {
                entry.Entity.CreatedById = userId.Value;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
        
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
    
    private Task<Guid?> GetAuthorizedUserIdentifier()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        
        if (httpContext is null)
        {
            return Task.FromResult<Guid?>(null);
        }
        
        var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (userIdClaim is not null && Guid.TryParse(userIdClaim, out var userId))
        {
            return Task.FromResult<Guid?>(userId);
        }
        
        return Task.FromResult<Guid?>(null);
    }
}