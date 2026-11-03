using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Core.Users.Results;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Users.Queries;

public record GetUserByIdQuery : IRequest<GetUserByIdQuery, Task<UserDto>>
{
    public required Guid UserId { get; init; }
}

internal sealed class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, Task<UserDto>>
{
    private readonly EiderRiderDbContext _dbContext;

    public GetUserByIdQueryHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .Where(x => x.Id == request.UserId)
            .Select(x => new UserDto
            {
                PhoneNumber = x.PhoneNumber,
                Email = x.Email,
                Username = x.UserName
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
        
        return user ?? throw new EntityNotFoundException("User not found for ID: " + request.UserId);
    }
}