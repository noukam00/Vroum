using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Vroum.Business.Services;
using Vroum.Data.Repositories;

namespace Vroum.ViewModels;

/// <summary>Ligne affichée sous forme de barre horizontale.</summary>
public sealed class LigneBarre
{
    public string Libelle { get; init; } = string.Empty;
    public double Valeur { get; init; }
    public string ValeurTexte { get; init; } = string.Empty;
    public double Largeur { get; init; }
}

/// <summary>Ligne du tableau des taux de remplissage.</summary>
public sealed class LigneRemplissage
{
    public string Libelle { get; init; } = string.Empty;
    public string DateAffichee { get; init; } = "—";
    public string PlacesTexte { get; init; } = "0 / 0";
    public string TauxTexte { get; init; } = "0 %";
    public double Largeur { get; init; }
    public double Taux { get; init; }
}

/// <summary>ViewModel du tableau de bord et des statistiques.</summary>
public sealed class DashboardViewModel : ViewModelBase
{
    private const double LargeurMaximale = 220d;

    private readonly StatistiquesService _service;

    private DateTime? _periodeDebut = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime? _periodeFin = DateTime.Today;
    private string _nombreReservations = "0";
    private string _chiffreAffaires = "0";
    private string _tauxRemplissage = "0 %";
    private string _tauxOccupationFlotte = "0 %";
    private string _detailFlotte = "0 / 0 véhicules";
    private string _statutMessage = "Prêt";
    private bool _estOccupe;

    public DashboardViewModel(StatistiquesService service)
    {
        _service = service;
        ActualiserCommand = new AsyncRelayCommand(ActualiserAsync, () => !EstOccupe);
    }

    public ObservableCollection<LigneBarre> ReservationsParStatut { get; } = new();

    public ObservableCollection<LigneBarre> TopVoyages { get; } = new();

    public ObservableCollection<LigneBarre> EvolutionReservations { get; } = new();

    public ObservableCollection<LigneRemplissage> RemplissageDeparts { get; } = new();

    public ICommand ActualiserCommand { get; }

    public DateTime? PeriodeDebut
    {
        get => _periodeDebut;
        set => SetProperty(ref _periodeDebut, value);
    }

    public DateTime? PeriodeFin
    {
        get => _periodeFin;
        set => SetProperty(ref _periodeFin, value);
    }

    public string NombreReservations
    {
        get => _nombreReservations;
        private set => SetProperty(ref _nombreReservations, value);
    }

    public string ChiffreAffaires
    {
        get => _chiffreAffaires;
        private set => SetProperty(ref _chiffreAffaires, value);
    }

    public string TauxRemplissage
    {
        get => _tauxRemplissage;
        private set => SetProperty(ref _tauxRemplissage, value);
    }

    public string TauxOccupationFlotte
    {
        get => _tauxOccupationFlotte;
        private set => SetProperty(ref _tauxOccupationFlotte, value);
    }

    public string DetailFlotte
    {
        get => _detailFlotte;
        private set => SetProperty(ref _detailFlotte, value);
    }

    public string StatutMessage
    {
        get => _statutMessage;
        private set => SetProperty(ref _statutMessage, value);
    }

    public bool EstOccupe
    {
        get => _estOccupe;
        private set
        {
            if (SetProperty(ref _estOccupe, value))
            {
                (ActualiserCommand as AsyncRelayCommand)?.RafraichirEtat();
            }
        }
    }

    public bool AucuneDonneeReservation => ReservationsParStatut.Count == 0;

    public bool AucuneDonneeTopVoyage => TopVoyages.Count == 0;

    public bool AucuneDonneeEvolution => EvolutionReservations.Count == 0;

    public bool AucunDepart => RemplissageDeparts.Count == 0;

    public Task InitialiserAsync() => ActualiserAsync();

    private async Task ActualiserAsync()
    {
        EstOccupe = true;

        try
        {
            var debut = PeriodeDebut ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fin = PeriodeFin ?? DateTime.Today;

            if (fin < debut)
            {
                (debut, fin) = (fin, debut);
            }

            var donnees = await _service.ChargerAsync(debut, fin);

            NombreReservations = donnees.NombreReservations.ToString(CultureInfo.InvariantCulture);
            ChiffreAffaires = $"{donnees.ChiffreAffaires:N0} FCFA";
            TauxRemplissage = $"{donnees.TauxRemplissageMoyen:F1} %";
            TauxOccupationFlotte = $"{donnees.Occupation.Taux:F1} %";
            DetailFlotte = $"{donnees.Occupation.VehiculesOccupes} / {donnees.Occupation.TotalVehicules} véhicules";

            RemplirBarres(ReservationsParStatut, donnees.ReservationsParStatut);
            RemplirBarres(TopVoyages, donnees.TopVoyages);
            RemplirBarres(EvolutionReservations, donnees.EvolutionReservations, 90d);

            RemplissageDeparts.Clear();
            foreach (var depart in donnees.RemplissageDeparts)
            {
                RemplissageDeparts.Add(new LigneRemplissage
                {
                    Libelle = depart.Libelle,
                    DateAffichee = depart.DateDepart?.ToString("dd/MM/yyyy HH:mm") ?? "—",
                    PlacesTexte = $"{depart.PlacesReservees} / {depart.Capacite}",
                    TauxTexte = $"{depart.Taux:F1} %",
                    Taux = depart.Taux,
                    Largeur = Math.Round(LargeurMaximale * Math.Clamp(depart.Taux, 0d, 100d) / 100d, 1)
                });
            }

            OnPropertyChanged(nameof(AucuneDonneeReservation));
            OnPropertyChanged(nameof(AucuneDonneeTopVoyage));
            OnPropertyChanged(nameof(AucuneDonneeEvolution));
            OnPropertyChanged(nameof(AucunDepart));

            StatutMessage = donnees.NombreReservations == 0 && donnees.RemplissageDeparts.Count == 0
                ? "Aucune donnée pour cette période"
                : $"Actualisé à {DateTime.Now:HH:mm}";
        }
        catch (Exception ex)
        {
            StatutMessage = $"Statistiques indisponibles : {ex.Message}";
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private static void RemplirBarres(ObservableCollection<LigneBarre> cible, IReadOnlyList<StatistiqueLigne> source, double largeurMaximale = LargeurMaximale)
    {
        cible.Clear();

        if (source.Count == 0)
        {
            return;
        }

        var maximum = source.Max(entree => entree.Valeur);

        foreach (var entree in source)
        {
            cible.Add(new LigneBarre
            {
                Libelle = entree.Libelle,
                Valeur = entree.Valeur,
                ValeurTexte = entree.Valeur.ToString("N0", CultureInfo.CurrentCulture),
                Largeur = maximum <= 0 ? 0 : Math.Round(largeurMaximale * entree.Valeur / maximum, 1)
            });
        }
    }
}
