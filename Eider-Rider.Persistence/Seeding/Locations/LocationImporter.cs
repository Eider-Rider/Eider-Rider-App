using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace Eider_Rider.Persistence.Seeding.Locations;

internal class LocationImporter
{
    public static List<LocationModel> Import()
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = ";",
            TrimOptions = TrimOptions.Trim,
        };

        using var reader = new StreamReader("../Locations.csv");
        using var csv = new CsvReader(reader, config);

        csv.Read();
        csv.ReadHeader();

        var headers = csv.HeaderRecord?
            .Select(header => header.Trim().TrimStart('@'))
            .ToArray();

        var locations = new List<LocationModel>();
        while (csv.Read())
        {
            var addressParts = new List<string>();
            for (var index = 2; index < csv.Parser.Count; index++)
            {
                var field = csv.GetField(index);
                if (!string.IsNullOrWhiteSpace(field))
                {
                    addressParts.Add(field.Trim());
                }
            }

            locations.Add(new LocationModel
            {
                Latitude = csv.GetField<double>(0),
                Longitude = csv.GetField<double>(1),
                Address = string.Join(", ", addressParts),
            });
        }

        return locations;
    }
}