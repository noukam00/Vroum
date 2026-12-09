namespace Vroum.Classes;

/// <summary>Itinéraire continu d'un départ, dessiné sur la carte.</summary>
public sealed class TrajetTrace
{
    public int DepartId { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateTime? DateDepart { get; set; }
    public bool EstEnCours { get; set; }
    public List<CoordonneeGps> Points { get; } = new();

    /// <summary>Couleur imposée par le cahier des charges pour les tracés.</summary>
    public string Couleur => "#E53935";

    public CoordonneeGps? PointDepart => Points.FirstOrDefault();
    public CoordonneeGps? PointArrivee => Points.LastOrDefault();

    public bool EstValide => Points.Count >= 2 && Points.All(p => p.EstValide);

    /// <summary>Longueur cumulée du tracé en kilomètres.</summary>
    public double DistanceKm
    {
        get
        {
            if (Points.Count < 2)
            {
                return 0;
            }

            var distance = 0d;
            for (var index = 1; index < Points.Count; index++)
            {
                distance += Points[index - 1].DistanceKmVers(Points[index]);
            }

            return Math.Round(distance, 1);
        }
    }

    public string TrajetAffiche =>
        $"{VilleDepart} → {VilleArrivee}";

    public string DetailAffiche =>
        $"{DistanceKm:F0} km · {Points.Count} point(s)";

    public override string ToString() => Libelle;
}
