namespace Eider_Rider.Api.Requests.Cars;

public record UpdateCarRequest
{
    public required Guid DriverId { get; init; }
    public required string Name { get; init; }
    public required int Seats { get; init; }
    public required decimal FuelConsumption { get; init; }
    public required string RegistrationNumber { get; init; }
}