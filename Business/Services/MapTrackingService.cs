using System.IO;
using GMap.NET;
using GMap.NET.MapProviders;
using Vroum.Classes;
using Vroum.Data.Repositories;
using Vroum.Utils;

namespace Vroum.Business.Services;

/// <summary>Chargement des tracés et suivi périodique des bus en cours de trajet.</summary>
public sealed class MapTrackingService : IDisposable
{
    private readonly GpsRepository _repository;
    private readonly AppConfig _configuration;
    private CancellationTokenSource? _annulation;
    private Task? _boucle;

    public MapTrackingService(GpsRepository repository, AppConfig configuration)
    {
        _repository = repository;
        _configuration = configuration;
        IntervalleSecondes = Math.Clamp(configuration.Map.RefreshIntervalSec, 1, 3600);
        CheminCache = ResoudreCheminCache(configuration.Map.CachePath);
        ConfigurerCache();
    }

    /// <summary>Intervalle de rafraîchissement lu dans refresh_interval_sec.</summary>
    public int IntervalleSecondes { get; }

    /// <summary>Dossier local du cache des tuiles OpenStreetMap.</summary>
    public string CheminCache { get; }

    public double LatitudeParDefaut => _configuration.Map.DefaultLat;
    public double LongitudeParDefaut => _configuration.Map.DefaultLng;
    public int ZoomParDefaut => _configuration.Map.DefaultZoom;

    public bool SuiviActif { get; private set; }

    /// <summary>Déclenché à chaque rafraîchissement réussi du suivi.</summary>
    public event EventHandler<IReadOnlyList<PositionBus>>? PositionsActualisees;

    /// <summary>Déclenché lorsqu'une actualisation échoue.</summary>
    public event EventHandler<string>? ErreurSurvenue;

    public Task<IReadOnlyList<TrajetTrace>> ChargerTracesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetTrajetsAsync(cancellationToken);

    public Task<IReadOnlyList<PositionBus>> ChargerPositionsEnCoursAsync(CancellationToken cancellationToken = default) =>
        _repository.GetPositionsEnCoursAsync(cancellationToken);

    /// <summary>Démarre la boucle de rafraîchissement en arrière-plan.</summary>
    public void DemarrerSuivi()
    {
        if (SuiviActif)
        {
            return;
        }

        SuiviActif = true;
        _annulation = new CancellationTokenSource();
        _boucle = BoucleSuiviAsync(_annulation.Token);
    }

    /// <summary>Arrête la boucle de rafraîchissement.</summary>
    public async Task ArreterSuiviAsync()
    {
        if (!SuiviActif)
        {
            return;
        }

        _annulation?.Cancel();

        if (_boucle is not null)
        {
            try
            {
                await _boucle;
            }
            catch (OperationCanceledException)
            {
                // Arrêt normal du suivi.
            }
        }

        _boucle = null;
        _annulation?.Dispose();
        _annulation = null;
        SuiviActif = false;
    }

    private async Task BoucleSuiviAsync(CancellationToken cancellationToken)
    {
        using var minuteur = new PeriodicTimer(TimeSpan.FromSeconds(IntervalleSecondes));

        try
        {
            while (await minuteur.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    var positions = await _repository.GetPositionsEnCoursAsync(cancellationToken);
                    PositionsActualisees?.Invoke(this, positions);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    ErreurSurvenue?.Invoke(this, ex.Message);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Arrêt demandé.
        }
    }

    private void ConfigurerCache()
    {
        try
        {
            Directory.CreateDirectory(CheminCache);
            GMaps.Instance.Mode = AccessMode.ServerAndCache;
        }
        catch (IOException ex)
        {
            ErreurSurvenue?.Invoke(this, $"Cache cartographique indisponible : {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            ErreurSurvenue?.Invoke(this, $"Accès au cache refusé : {ex.Message}");
        }
    }

    private static string ResoudreCheminCache(string chemin)
    {
        return Path.IsPathRooted(chemin)
            ? chemin
            : Path.Combine(AppContext.BaseDirectory, chemin);
    }

    public void Dispose()
    {
        _annulation?.Cancel();
        _annulation?.Dispose();
    }
}
