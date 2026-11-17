namespace Eider_Rider.Persistence.Seeding.Locations;

public class LocationModel
{
    public required double Latitude { get; init; }

    public required double Longitude { get; init; }

    public required string Address { get; init; }
}