using System.Windows;
using Vroum.Business.Services;
using Vroum.Data;
using Vroum.Data.Repositories;
using Vroum.Utils;
using Vroum.ViewModels;

namespace Vroum.Views;

/// <summary>Fenêtre principale qui héberge la carte et le tableau de bord.</summary>
public partial class MainWindow : Window
{
    private readonly MySqlDbContext _context;

    public MainWindow()
    {
        InitializeComponent();

        var configuration = YamlConfigLoader.Charger();
        _context = new MySqlDbContext(configuration.BuildConnectionString());

        var gpsRepository = new GpsRepository(_context);
        var suiviService = new MapTrackingService(gpsRepository, configuration);
        var statistiquesService = new StatistiquesService(gpsRepository);

        VueCarte.DataContext = new MapViewModel(suiviService);
        VueTableauDeBord.DataContext = new DashboardViewModel(statistiquesService);

        Closed += OnFenetreFermee;
    }

    private async void OnFenetreFermee(object? expediteur, EventArgs e)
    {
        await _context.DisposeAsync();
    }
}
