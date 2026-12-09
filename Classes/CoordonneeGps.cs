namespace Vroum.Classes;

/// <summary>Point géographique (latitude, longitude) horodaté.</summary>
public sealed class CoordonneeGps
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Ville { get; set; } = string.Empty;
    public DateTime? DateReleve { get; set; }

    public bool EstValide =>
        Latitude is >= -90 and <= 90 &&
        Longitude is >= -180 and <= 180 &&
        (Latitude != 0 || Longitude != 0);

    /// <summary>Distance en kilomètres vers un autre point (formule de Haversine).</summary>
    public double DistanceKmVers(CoordonneeGps autre)
    {
        const double rayonTerreKm = 6371d;
        const double degreEnRadians = Math.PI / 180d;

        var deltaLatitude = (autre.Latitude - Latitude) * degreEnRadians;
        var deltaLongitude = (autre.Longitude - Longitude) * degreEnRadians;
        var latitude1 = Latitude * degreEnRadians;
        var latitude2 = autre.Latitude * degreEnRadians;

        var a = Math.Sin(deltaLatitude / 2) * Math.Sin(deltaLatitude / 2) +
                Math.Cos(latitude1) * Math.Cos(latitude2) *
                Math.Sin(deltaLongitude / 2) * Math.Sin(deltaLongitude / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return rayonTerreKm * c;
    }

    public override string ToString() =>
        string.IsNullOrWhiteSpace(Ville)
            ? $"{Latitude:F5}, {Longitude:F5}"
            : $"{Ville} ({Latitude:F5}, {Longitude:F5})";
}
