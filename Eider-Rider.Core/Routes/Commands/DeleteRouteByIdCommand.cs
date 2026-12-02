using DispatchR.Abstractions.Send;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Routes.Commands;


public record DeleteRouteByIdCommand : IRequest<DeleteRouteByIdCommand, Task<bool>>
{
    public required Guid RouteId { get; init; }
    public required Guid DriverId { get; init; }
}

internal class DeleteRouteByIdCommandHandler : IRequestHandler<DeleteRouteByIdCommand, Task<bool>>
{
    private readonly EiderRiderDbContext _context;

    public DeleteRouteByIdCommandHandler(EiderRiderDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteRouteByIdCommand request, CancellationToken ct)
    {
        var route = await _context.Routes
            .FirstOrDefaultAsync(x => x.Id == request.RouteId && x.DriverId == request.DriverId, ct);

        if (route is null)
        {
            return false;
        }
        _context.Routes.Remove(route);
        await _context.SaveChangesAsync(ct);
        return true;
    }
}