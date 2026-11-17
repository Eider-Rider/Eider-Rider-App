using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;

namespace Eider_Rider.Core.Routes.Commands;


public record DeleteRouteByIdCommand : IRequest<DeleteRouteByIdCommand, Task>
{
    public required Guid RouteId { get; init; }
}

internal class DeleteRouteByIdCommandHandler : IRequestHandler<DeleteRouteByIdCommand, Task>
{
    private readonly EiderRiderDbContext _context;

    public DeleteRouteByIdCommandHandler(EiderRiderDbContext context)
    {
        _context = context;
    }

    public async Task Handle(DeleteRouteByIdCommand request, CancellationToken ct)
    {
        var route = await _context.Routes.FindAsync(request.RouteId, ct);

        if (route is null)
        {
            throw new EntityNotFoundException("Route not found for ID: " + request.RouteId);
        }
        _context.Routes.Remove(route);
        await _context.SaveChangesAsync(ct);
    }
}