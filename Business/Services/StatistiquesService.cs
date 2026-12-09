using Vroum.Data.Repositories;

namespace Vroum.Business.Services;

/// <summary>Ligne d'indicateur prête à afficher dans le tableau de bord.</summary>
public sealed record StatistiqueLigne(string Libelle, double Valeur);

/// <summary>Photo des indicateurs du tableau de bord pour une période donnée.</summary>
public sealed record TableauDeBordDonnees(
    int NombreReservations,
    decimal ChiffreAffaires,
    IReadOnlyList<StatistiqueLigne> ReservationsParStatut,
    IReadOnlyList<StatistiqueLigne> EvolutionReservations,
    IReadOnlyList<StatistiqueLigne> TopVoyages,
    IReadOnlyList<RemplissageDepart> RemplissageDeparts,
    OccupationFlotte Occupation)
{
    public double TauxRemplissageMoyen =>
        RemplissageDeparts.Count == 0
            ? 0
            : Math.Round(RemplissageDeparts.Average(depart => depart.Taux), 1);
}

/// <summary>Calcule les indicateurs statistiques du tableau de bord.</summary>
public sealed class StatistiquesService
{
    private readonly GpsRepository _repository;

    public StatistiquesService(GpsRepository repository)
    {
        _repository = repository;
    }

    public async Task<TableauDeBordDonnees> ChargerAsync(DateTime debut, DateTime fin, CancellationToken cancellationToken = default)
    {
        var debutJour = debut.Date;
        var finJour = fin.Date.AddDays(1);

        var parStatut = await _repository.GetReservationsParStatutAsync(debutJour, finJour, cancellationToken);
        var parJour = await _repository.GetReservationsParJourAsync(debutJour, finJour, cancellationToken);
        var chiffreAffaires = await _repository.GetChiffreAffairesAsync(debutJour, finJour, cancellationToken);
        var topVoyages = await _repository.GetTopVoyagesAsync(debutJour, finJour, 5, cancellationToken);
        var remplissage = await _repository.GetTauxRemplissageAsync(cancellationToken);
        var occupation = await _repository.GetOccupationFlotteAsync(cancellationToken);

        return new TableauDeBordDonnees(
            parStatut.Sum(entree => entree.Nombre),
            chiffreAffaires,
            parStatut.Select(entree => new StatistiqueLigne(entree.Statut, entree.Nombre)).ToList(),
            parJour.Select(entree => new StatistiqueLigne(entree.Jour.ToString("dd/MM"), entree.Nombre)).ToList(),
            topVoyages.Select(entree => new StatistiqueLigne(entree.Libelle, entree.NombreReservations)).ToList(),
            remplissage,
            occupation);
    }
}
