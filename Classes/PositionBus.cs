namespace Vroum.Classes;

/// <summary>Dernière position connue d'un bus dont le départ est en cours.</summary>
public sealed class PositionBus
{
    public int DepartId { get; set; }
    public string Immatriculation { get; set; } = string.Empty;
    public string LibelleVoyage { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? VitesseKmh { get; set; }
    public int? CapDegres { get; set; }
    public DateTime DatePosition { get; set; }

    public bool EstValide =>
        Latitude is >= -90 and <= 90 &&
        Longitude is >= -135 and <= 180 &&
        (Latitude != 0 || Longitude != 0);

    public string VehiculeAffiche =>
        string.IsNullOrWhiteSpace(LibelleVoyage)
            ? $"Bus {Immatriculation}"
            : $"Bus {Immatriculation} — {LibelleVoyage}";

    public string VitesseAffichee => VitesseKmh.HasValue ? $"{VitesseKmh.Value:F0} km/h" : "—";

    public string HeureAffichee => DatePosition.ToString("HH:mm:ss");

    public CoordonneeGps VersCoordonnee() => new()
    {
        Latitude = Latitude,
        Longitude = Longitude,
        Ville = Immatriculation,
        DateReleve = DatePosition
    };

    public override string ToString() => VehiculeAffiche;
}
