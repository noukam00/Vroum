using MySqlConnector;
using Vroum.Classes;
using Vroum.Data;

namespace Vroum.Data.Repositories;

/// <summary>Résultat d'agrégation pour une réservation regroupée par statut.</summary>
public sealed record ReservationParStatut(string Statut, int Nombre);

/// <summary>Résultat d'agrégation pour les réservations d'une journée.</summary>
public sealed record ReservationParJour(DateTime Jour, int Nombre);

/// <summary>Résultat d'agrégation pour un voyage demandé.</summary>
public sealed record VoyageDemande(string Libelle, int NombreReservations);

/// <summary>Taux de remplissage d'un départ.</summary>
public sealed record RemplissageDepart(int DepartId, string Libelle, DateTime? DateDepart, int PlacesReservees, int Capacite)
{
    public double Taux => Capacite > 0 ? Math.Round(100d * PlacesReservees / Capacite, 1) : 0d;
}

/// <summary>Taux d'occupation du parc de location.</summary>
public sealed record OccupationFlotte(int TotalVehicules, int VehiculesOccupes)
{
    public double Taux => TotalVehicules > 0 ? Math.Round(100d * VehiculesOccupes / TotalVehicules, 1) : 0d;
}

/// <summary>Accès aux données GPS et aux agrégations du tableau de bord.</summary>
public sealed class GpsRepository
{
    private readonly MySqlDbContext _context;

    public GpsRepository(MySqlDbContext context)
    {
        _context = context;
    }

    /// <summary>Charge tous les tracés enregistrés, regroupés par départ.</summary>
    public async Task<IReadOnlyList<TrajetTrace>> GetTrajetsAsync(CancellationToken cancellationToken = default)
    {
        var traces = new Dictionary<int, TrajetTrace>();

        try
        {
            var connexion = await _context.OuvrirAsync(cancellationToken);
            await using var commande = new MySqlCommand(
                "SELECT depart_id, ordre, ville, latitude, longitude FROM trajet_point ORDER BY depart_id, ordre",
                connexion);
            await using var lecteur = await commande.ExecuteReaderAsync(cancellationToken);

            while (await lecteur.ReadAsync(cancellationToken))
            {
                var departId = lecteur.GetInt32(0);
                if (!traces.TryGetValue(departId, out var trace))
                {
                    trace = new TrajetTrace { DepartId = departId };
                    traces[departId] = trace;
                }

                trace.Points.Add(new CoordonneeGps
                {
                    Ville = lecteur.IsDBNull(2) ? string.Empty : lecteur.GetString(2),
                    Latitude = (double)lecteur.GetDecimal(3),
                    Longitude = (double)lecteur.GetDecimal(4)
                });
            }
        }
        catch (MySqlException)
        {
            return Array.Empty<TrajetTrace>();
        }
        catch (InvalidOperationException)
        {
            return Array.Empty<TrajetTrace>();
        }

        var informations = await ChargerInformationsDepartsAsync(cancellationToken);

        foreach (var (departId, trace) in traces)
        {
            if (informations.TryGetValue(departId, out var info))
            {
                trace.Libelle = info.Libelle;
                trace.VilleDepart = info.VilleDepart;
                trace.VilleArrivee = info.VilleArrivee;
                trace.DateDepart = info.DateDepart;
                trace.EstEnCours = info.EnCours;
            }

            if (string.IsNullOrWhiteSpace(trace.Libelle))
            {
                trace.Libelle = $"Départ #{departId}";
            }

            if (string.IsNullOrWhiteSpace(trace.VilleDepart))
            {
                trace.VilleDepart = trace.PointDepart?.Ville ?? "Départ";
            }

            if (string.IsNullOrWhiteSpace(trace.VilleArrivee))
            {
                trace.VilleArrivee = trace.PointArrivee?.Ville ?? "Arrivée";
            }
        }

        return traces.Values
            .OrderBy(trace => trace.Libelle)
            .ToList();
    }

    /// <summary>Charge les positions courantes des départs au statut « En cours ».</summary>
    public async Task<IReadOnlyList<PositionBus>> GetPositionsEnCoursAsync(CancellationToken cancellationToken = default)
    {
        var positions = new List<PositionBus>();

        const string sql = @"
SELECT p.depart_id,
       p.latitude,
       p.longitude,
       p.vitesse_kmh,
       p.cap_degres,
       p.date_position,
       COALESCE(b.immatriculation, CONCAT('Bus #', d.bus_id)) AS immatriculation,
       COALESCE(v.libelle, CONCAT('Départ #', d.id))           AS libelle
FROM position_bus p
INNER JOIN depart d ON d.id = p.depart_id
INNER JOIN (
    SELECT depart_id, MAX(date_position) AS derniere_position
    FROM position_bus
    GROUP BY depart_id
) dernier ON dernier.depart_id = p.depart_id AND dernier.derniere_position = p.date_position
LEFT JOIN bus b ON b.id = d.bus_id
LEFT JOIN voyage v ON v.id = d.voyage_id
WHERE d.statut = 'En cours'
ORDER BY p.depart_id";

        try
        {
            var connexion = await _context.OuvrirAsync(cancellationToken);
            await using var commande = new MySqlCommand(sql, connexion);
            await using var lecteur = await commande.ExecuteReaderAsync(cancellationToken);

            while (await lecteur.ReadAsync(cancellationToken))
            {
                positions.Add(new PositionBus
                {
                    DepartId = lecteur.GetInt32(0),
                    Latitude = (double)lecteur.GetDecimal(1),
                    Longitude = (double)lecteur.GetDecimal(2),
                    VitesseKmh = lecteur.IsDBNull(3) ? null : (double)lecteur.GetDecimal(3),
                    CapDegres = lecteur.IsDBNull(4) ? null : lecteur.GetInt32(4),
                    DatePosition = lecteur.GetDateTime(5),
                    Immatriculation = lecteur.IsDBNull(6) ? "—" : lecteur.GetString(6),
                    LibelleVoyage = lecteur.IsDBNull(7) ? string.Empty : lecteur.GetString(7)
                });
            }
        }
        catch (MySqlException)
        {
            return Array.Empty<PositionBus>();
        }

        return positions;
    }

    /// <summary>Enregistre une position GPS pour un départ suivi.</summary>
    public async Task EnregistrerPositionAsync(PositionBus position, CancellationToken cancellationToken = default)
    {
        const string sql = @"
INSERT INTO position_bus (depart_id, latitude, longitude, vitesse_kmh, cap_degres, date_position)
VALUES (@depart_id, @latitude, @longitude, @vitesse, @cap, @date)";

        try
        {
            await _context.ExecuterAsync(
                sql,
                cancellationToken,
                new MySqlParameter("@depart_id", position.DepartId),
                new MySqlParameter("@latitude", position.Latitude),
                new MySqlParameter("@longitude", position.Longitude),
                new MySqlParameter("@vitesse", (object?)position.VitesseKmh ?? DBNull.Value),
                new MySqlParameter("@cap", (object?)position.CapDegres ?? DBNull.Value),
                new MySqlParameter("@date", position.DatePosition == default ? DateTime.Now : position.DatePosition));
        }
        catch (MySqlException)
        {
            // Le suivi ne doit pas interrompre l'application si la base est indisponible.
        }
    }

    /// <summary>Nombre de réservations par statut sur une période.</summary>
    public async Task<IReadOnlyList<ReservationParStatut>> GetReservationsParStatutAsync(DateTime debut, DateTime fin, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT COALESCE(r.statut, 'Inconnu') AS statut, COUNT(*) AS total
FROM reservation r
WHERE r.date_reservation >= @debut AND r.date_reservation < @fin
GROUP BY COALESCE(r.statut, 'Inconnu')
ORDER BY total DESC";

        var resultat = new List<ReservationParStatut>();

        try
        {
            var connexion = await _context.OuvrirAsync(cancellationToken);
            await using var commande = new MySqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@debut", debut);
            commande.Parameters.AddWithValue("@fin", fin);
            await using var lecteur = await commande.ExecuteReaderAsync(cancellationToken);

            while (await lecteur.ReadAsync(cancellationToken))
            {
                resultat.Add(new ReservationParStatut(lecteur.GetString(0), lecteur.GetInt32(1)));
            }
        }
        catch (MySqlException)
        {
            return Array.Empty<ReservationParStatut>();
        }

        return resultat;
    }

    /// <summary>Nombre de réservations par jour sur une période.</summary>
    public async Task<IReadOnlyList<ReservationParJour>> GetReservationsParJourAsync(DateTime debut, DateTime fin, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT DATE(r.date_reservation) AS jour, COUNT(*) AS total
FROM reservation r
WHERE r.date_reservation >= @debut AND r.date_reservation < @fin
GROUP BY DATE(r.date_reservation)
ORDER BY jour";

        var resultat = new List<ReservationParJour>();

        try
        {
            var connexion = await _context.OuvrirAsync(cancellationToken);
            await using var commande = new MySqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@debut", debut);
            commande.Parameters.AddWithValue("@fin", fin);
            await using var lecteur = await commande.ExecuteReaderAsync(cancellationToken);

            while (await lecteur.ReadAsync(cancellationToken))
            {
                resultat.Add(new ReservationParJour(lecteur.GetDateTime(0), lecteur.GetInt32(1)));
            }
        }
        catch (MySqlException)
        {
            return Array.Empty<ReservationParJour>();
        }

        return resultat;
    }

    /// <summary>Chiffre d'affaires encaissé sur une période.</summary>
    public async Task<decimal> GetChiffreAffairesAsync(DateTime debut, DateTime fin, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT COALESCE(SUM(p.montant), 0)
FROM paiement p
WHERE p.statut = 'Payé'
  AND p.date_paiement >= @debut AND p.date_paiement < @fin";

        try
        {
            var valeur = await _context.ExecuterScalaireAsync(
                sql,
                cancellationToken,
                new MySqlParameter("@debut", debut),
                new MySqlParameter("@fin", fin));

            return valeur is null or DBNull ? 0m : Convert.ToDecimal(valeur);
        }
        catch (MySqlException)
        {
            return 0m;
        }
    }

    /// <summary>Voyages les plus demandés sur une période.</summary>
    public async Task<IReadOnlyList<VoyageDemande>> GetTopVoyagesAsync(DateTime debut, DateTime fin, int limite = 5, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT COALESCE(v.libelle, CONCAT('Voyage #', v.id)) AS libelle, COUNT(r.id) AS total
FROM reservation r
INNER JOIN depart d ON d.id = r.depart_id
INNER JOIN voyage v ON v.id = d.voyage_id
WHERE r.date_reservation >= @debut AND r.date_reservation < @fin
  AND r.statut <> 'Annulée'
GROUP BY v.id, v.libelle
ORDER BY total DESC
LIMIT @limite";

        var resultat = new List<VoyageDemande>();

        try
        {
            var connexion = await _context.OuvrirAsync(cancellationToken);
            await using var commande = new MySqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@debut", debut);
            commande.Parameters.AddWithValue("@fin", fin);
            commande.Parameters.AddWithValue("@limite", Math.Clamp(limite, 1, 20));
            await using var lecteur = await commande.ExecuteReaderAsync(cancellationToken);

            while (await lecteur.ReadAsync(cancellationToken))
            {
                resultat.Add(new VoyageDemande(lecteur.GetString(0), lecteur.GetInt32(1)));
            }
        }
        catch (MySqlException)
        {
            return Array.Empty<VoyageDemande>();
        }

        return resultat;
    }

    /// <summary>Taux de remplissage des prochains départs.</summary>
    public async Task<IReadOnlyList<RemplissageDepart>> GetTauxRemplissageAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT d.id,
       COALESCE(v.libelle, CONCAT('Départ #', d.id)) AS libelle,
       d.date_depart,
       COALESCE(b.capacite, 0) AS capacite,
       (SELECT COUNT(*)
        FROM voyageur vr
        INNER JOIN reservation r ON r.id = vr.reservation_id
        WHERE r.depart_id = d.id AND r.statut <> 'Annulée') AS places_reservees
FROM depart d
LEFT JOIN voyage v ON v.id = d.voyage_id
LEFT JOIN bus b ON b.id = d.bus_id
WHERE d.date_depart >= CURDATE()
ORDER BY d.date_depart
LIMIT 15";

        var resultat = new List<RemplissageDepart>();

        try
        {
            var connexion = await _context.OuvrirAsync(cancellationToken);
            await using var commande = new MySqlCommand(sql, connexion);
            await using var lecteur = await commande.ExecuteReaderAsync(cancellationToken);

            while (await lecteur.ReadAsync(cancellationToken))
            {
                resultat.Add(new RemplissageDepart(
                    lecteur.GetInt32(0),
                    lecteur.GetString(1),
                    lecteur.IsDBNull(2) ? null : lecteur.GetDateTime(2),
                    Convert.ToInt32(lecteur.GetValue(4)),
                    Convert.ToInt32(lecteur.GetValue(3))));
            }
        }
        catch (MySqlException)
        {
            return Array.Empty<RemplissageDepart>();
        }

        return resultat;
    }

    /// <summary>Taux d'occupation du parc de véhicules de location.</summary>
    public async Task<OccupationFlotte> GetOccupationFlotteAsync(CancellationToken cancellationToken = default)
    {
        const string sqlTotal = "SELECT COUNT(*) FROM vehicule";
        const string sqlOccupes = @"
SELECT COUNT(DISTINCT l.vehicule_id)
FROM location l
WHERE l.date_debut <= CURDATE() AND l.date_fin >= CURDATE()
  AND l.statut NOT IN ('Annulée', 'Terminée')";

        try
        {
            var total = await _context.ExecuterScalaireAsync(sqlTotal, cancellationToken);
            var occupes = await _context.ExecuterScalaireAsync(sqlOccupes, cancellationToken);

            return new OccupationFlotte(
                total is null or DBNull ? 0 : Convert.ToInt32(total),
                occupes is null or DBNull ? 0 : Convert.ToInt32(occupes));
        }
        catch (MySqlException)
        {
            return new OccupationFlotte(0, 0);
        }
    }

    private async Task<Dictionary<int, InfoDepart>> ChargerInformationsDepartsAsync(CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT d.id,
       COALESCE(v.libelle, CONCAT('Départ #', d.id)) AS libelle,
       COALESCE(v.ville_depart, '')                   AS ville_depart,
       COALESCE(v.ville_arrivee, '')                  AS ville_arrivee,
       d.date_depart,
       d.statut
FROM depart d
LEFT JOIN voyage v ON v.id = d.voyage_id";

        var informations = new Dictionary<int, InfoDepart>();

        try
        {
            var connexion = await _context.OuvrirAsync(cancellationToken);
            await using var commande = new MySqlCommand(sql, connexion);
            await using var lecteur = await commande.ExecuteReaderAsync(cancellationToken);

            while (await lecteur.ReadAsync(cancellationToken))
            {
                informations[lecteur.GetInt32(0)] = new InfoDepart(
                    lecteur.GetString(1),
                    lecteur.GetString(2),
                    lecteur.GetString(3),
                    lecteur.IsDBNull(4) ? null : lecteur.GetDateTime(4),
                    string.Equals(lecteur.GetString(5), "En cours", StringComparison.OrdinalIgnoreCase));
            }
        }
        catch (MySqlException)
        {
            return informations;
        }

        return informations;
    }

    private sealed record InfoDepart(string Libelle, string VilleDepart, string VilleArrivee, DateTime? DateDepart, bool EnCours);
}
