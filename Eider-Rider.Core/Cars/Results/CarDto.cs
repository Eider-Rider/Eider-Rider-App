namespace Eider_Rider.Core.Cars.Results;

public class CarDto
{
    public required string Name { get; init; }
    public required int Seats { get; init; }
    public required decimal FuelConsumption { get; init; }
    public required string RegistrationNumber { get; init; }
}