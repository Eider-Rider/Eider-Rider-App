namespace Eider_Rider.Api.Requests.Cars;

public record CreateCarRequest
{
    public required string Name { get; init; }
    public required string RegistrationNumber { get; init; }
    public required decimal FuelConsumption { get; init; }
    public required int Seats { get; init; }
}