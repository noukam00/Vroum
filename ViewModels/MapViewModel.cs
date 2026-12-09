using System.Collections.ObjectModel;
using System.Windows.Input;
using Vroum.Business.Services;
using Vroum.Classes;

namespace Vroum.ViewModels;

/// <summary>ViewModel des deux sous-onglets cartographiques.</summary>
public sealed class MapViewModel : ViewModelBase
{
    private readonly MapTrackingService _service;
    private readonly SynchronizationContext? _contexte;

    private TrajetTrace? _trajetSelectionne;
    private string _statutMessage = "Prêt";
    private string _derniereActualisation = "—";
    private bool _suiviActif;
    private bool _estOccupe;
    private bool _aucunTrajet;
    private bool _aucunePosition;

    public MapViewModel(MapTrackingService service)
    {
        _service = service;
        _contexte = SynchronizationContext.Current;

        IntervalleSecondes = service.IntervalleSecondes;
        LatitudeParDefaut = service.LatitudeParDefaut;
        LongitudeParDefaut = service.LongitudeParDefaut;
        ZoomParDefaut = service.ZoomParDefaut;
        CheminCache = service.CheminCache;

        ActualiserCommand = new AsyncRelayCommand(ActualiserAsync);
        DemarrerSuiviCommand = new RelayCommand(DemarrerSuivi, () => !SuiviActif);
        ArreterSuiviCommand = new AsyncRelayCommand(ArreterSuiviAsync, () => SuiviActif);

        _service.PositionsActualisees += OnPositionsActualisees;
        _service.ErreurSurvenue += OnErreurSurvenue;
    }

    public ObservableCollection<TrajetTrace> Trajets { get; } = new();

    public ObservableCollection<PositionBus> Positions { get; } = new();

    public int IntervalleSecondes { get; }

    public double LatitudeParDefaut { get; }

    public double LongitudeParDefaut { get; }

    public int ZoomParDefaut { get; }

    public string CheminCache { get; }

    public ICommand ActualiserCommand { get; }

    public ICommand DemarrerSuiviCommand { get; }

    public ICommand ArreterSuiviCommand { get; }

    public string StatutMessage
    {
        get => _statutMessage;
        private set => SetProperty(ref _statutMessage, valeur: value);
    }

    public string DerniereActualisation
    {
        get => _derniereActualisation;
        private set => SetProperty(ref _derniereActualisation, value);
    }

    public bool SuiviActif
    {
        get => _suiviActif;
        private set
        {
            if (SetProperty(ref _suiviActif, value))
            {
                (DemarrerSuiviCommand as RelayCommand)?.RafraichirEtat();
                (ArreterSuiviCommand as AsyncRelayCommand)?.RafraichirEtat();
            }
        }
    }

    public bool EstOccupe
    {
        get => _estOccupe;
        private set => SetProperty(ref _estOccupe, value);
    }

    public bool AucunTrajet
    {
        get => _aucunTrajet;
        private set => SetProperty(ref _aucunTrajet, value);
    }

    public bool AucunePosition
    {
        get => _aucunePosition;
        private set => SetProperty(ref _aucunePosition, value);
    }

    public TrajetTrace? TrajetSelectionne
    {
        get => _trajetSelectionne;
        set => SetProperty(ref _trajetSelectionne, value);
    }

    /// <summary>Déclenché après le chargement des tracés.</summary>
    public event EventHandler<IReadOnlyList<TrajetTrace>>? TracesChargees;

    /// <summary>Déclenché après chaque rafraîchissement du suivi.</summary>
    public event EventHandler<IReadOnlyList<PositionBus>>? PositionsChargees;

    /// <summary>Premier chargement : tracés, positions puis démarrage du suivi.</summary>
    public async Task InitialiserAsync()
    {
        await ChargerTracesAsync();
        await ChargerPositionsAsync();
        DemarrerSuivi();
    }

    private async Task ActualiserAsync()
    {
        await ChargerTracesAsync();
        await ChargerPositionsAsync();
        DemarrerSuivi();
    }

    private async Task ChargerTracesAsync()
    {
        EstOccupe = true;

        try
        {
            var traces = await _service.ChargerTracesAsync();
            var precedemmentSelectionne = TrajetSelectionne?.DepartId;

            Trajets.Clear();
            foreach (var trace in traces)
            {
                Trajets.Add(trace);
            }

            AucunTrajet = Trajets.Count == 0;
            TrajetSelectionne = Trajets.FirstOrDefault(trace => trace.DepartId == precedemmentSelectionne)
                                ?? Trajets.FirstOrDefault();

            StatutMessage = AucunTrajet
                ? "Aucun trajet enregistré"
                : $"{Trajets.Count} trajet(s) chargé(s)";

            TracesChargees?.Invoke(this, traces);
        }
        catch (Exception ex)
        {
            AucunTrajet = true;
            StatutMessage = $"Lecture des tracés impossible : {ex.Message}";
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private async Task ChargerPositionsAsync()
    {
        try
        {
            var positions = await _service.ChargerPositionsEnCoursAsync();
            RemplacerPositions(positions);
        }
        catch (Exception ex)
        {
            AucunePosition = true;
            StatutMessage = $"Suivi indisponible : {ex.Message}";
        }
    }

    private void DemarrerSuivi()
    {
        if (SuiviActif)
        {
            return;
        }

        _service.DemarrerSuivi();
        SuiviActif = true;
        StatutMessage = $"Suivi actif — rafraîchissement toutes les {IntervalleSecondes} s";
    }

    /// <summary>Arrête la boucle de rafraîchissement du suivi.</summary>
    public async Task ArreterSuiviAsync()
    {
        await _service.ArreterSuiviAsync();
        SuiviActif = false;
        StatutMessage = "Suivi arrêté";
    }

    private void OnPositionsActualisees(object? expediteur, IReadOnlyList<PositionBus> positions)
    {
        ExecuterSurUiThread(() => RemplacerPositions(positions));
    }

    private void OnErreurSurvenue(object? expediteur, string message)
    {
        ExecuterSurUiThread(() => StatutMessage = message);
    }

    private void RemplacerPositions(IReadOnlyList<PositionBus> positions)
    {
        Positions.Clear();
        foreach (var position in positions)
        {
            Positions.Add(position);
        }

        AucunePosition = Positions.Count == 0;
        DerniereActualisation = DateTime.Now.ToString("HH:mm:ss");
        PositionsChargees?.Invoke(this, positions);
    }

    private void ExecuterSurUiThread(Action action)
    {
        if (_contexte is null || SynchronizationContext.Current == _contexte)
        {
            action();
            return;
        }

        _contexte.Post(_ => action(), null);
    }
}
