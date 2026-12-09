using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsPresentation;
using Vroum.Classes;
using Vroum.ViewModels;

namespace Vroum.Views;

/// <summary>Vue cartographique : rendu des tracés et des positions en direct.</summary>
public partial class MapView : UserControl
{
    private MapViewModel? _modele;
    private bool _cartesInitialisees;

    public MapView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnChargement;
        Unloaded += OnDechargement;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_modele is not null)
        {
            _modele.TracesChargees -= OnTracesChargees;
            _modele.PositionsChargees -= OnPositionsChargees;
            _modele.PropertyChanged -= OnProprieteChangee;
        }

        _modele = e.NewValue as MapViewModel;

        if (_modele is null)
        {
            return;
        }

        _modele.TracesChargees += OnTracesChargees;
        _modele.PositionsChargees += OnPositionsChargees;
        _modele.PropertyChanged += OnProprieteChangee;

        InitialiserCartes();
    }

    private async void OnChargement(object sender, RoutedEventArgs e)
    {
        if (_modele is null)
        {
            return;
        }

        try
        {
            await _modele.InitialiserAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cartographie", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void OnDechargement(object sender, RoutedEventArgs e)
    {
        if (_modele is null)
        {
            return;
        }

        await _modele.ArreterSuiviAsync();
    }

    private void InitialiserCartes()
    {
        if (_cartesInitialisees || _modele is null)
        {
            return;
        }

        ConfigurerCarte(CarteTraces);
        ConfigurerCarte(CarteSuivi);
        _cartesInitialisees = true;
    }

    private void ConfigurerCarte(GMapControl carte)
    {
        if (_modele is null)
        {
            return;
        }

        GMaps.Instance.Mode = AccessMode.ServerAndCache;
        carte.MapProvider = GMapProviders.OpenStreetMap;
        carte.MinZoom = 3;
        carte.MaxZoom = 18;
        carte.Zoom = _modele.ZoomParDefaut;
        carte.Position = new PointLatLng(_modele.LatitudeParDefaut, _modele.LongitudeParDefaut);
        carte.CacheLocation = _modele.CheminCache;
        carte.ShowCenter = false;
        carte.CanDragMap = true;
        carte.DragButton = System.Windows.Input.MouseButton.Left;
    }

    private void OnTracesChargees(object? expediteur, IReadOnlyList<TrajetTrace> traces)
    {
        Dispatcher.Invoke(() => DessinerTraces(traces));
    }

    private void OnPositionsChargees(object? expediteur, IReadOnlyList<PositionBus> positions)
    {
        Dispatcher.Invoke(() => DessinerPositions(positions));
    }

    private void OnProprieteChangee(object? expediteur, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MapViewModel.TrajetSelectionne) && _modele?.TrajetSelectionne is { EstValide: true } trajet)
        {
            CentrerSurTrajet(CarteTraces, trajet);
        }
    }

    private void DessinerTraces(IReadOnlyList<TrajetTrace> traces)
    {
        CarteTraces.Markers.Clear();

        var trajetsValides = traces.Where(trajet => trajet.EstValide).ToList();

        if (trajetsValides.Count == 0)
        {
            return;
        }

        var latitudeMin = trajetsValides.SelectMany(trajet => trajet.Points).Min(point => point.Latitude);
        var latitudeMax = trajetsValides.SelectMany(trajet => trajet.Points).Max(point => point.Latitude);
        var longitudeMin = trajetsValides.SelectMany(trajet => trajet.Points).Min(point => point.Longitude);
        var longitudeMax = trajetsValides.SelectMany(trajet => trajet.Points).Max(point => point.Longitude);

        foreach (var trajet in trajetsValides)
        {
            var points = trajet.Points
                .Select(point => new PointLatLng(point.Latitude, point.Longitude))
                .ToList();

            CarteTraces.Markers.Add(new GMapRouteRouge(points));

            if (trajet.PointDepart is not null)
            {
                AjouterMarqueur(CarteTraces, trajet.PointDepart, Color.FromRgb(0x12, 0xB7, 0x6A), "Départ");
            }

            if (trajet.PointArrivee is not null)
            {
                AjouterMarqueur(CarteTraces, trajet.PointArrivee, Color.FromRgb(0xB4, 0x23, 0x18), "Arrivée");
            }
        }

        CarteTraces.Position = new PointLatLng(
            (latitudeMin + latitudeMax) / 2,
            (longitudeMin + longitudeMax) / 2);

        CarteTraces.Zoom = CalculerZoom(latitudeMin, latitudeMax, longitudeMin, longitudeMax);
    }

    private void DessinerPositions(IReadOnlyList<PositionBus> positions)
    {
        CarteSuivi.Markers.Clear();

        foreach (var position in positions.Where(entree => entree.EstValide))
        {
            var marqueur = new GMapMarker(new PointLatLng(position.Latitude, position.Longitude))
            {
                Shape = new Ellipse
                {
                    Width = 20,
                    Height = 20,
                    Fill = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)),
                    Stroke = Brushes.White,
                    StrokeThickness = 2,
                    ToolTip = $"{position.VehiculeAffiche}\n{position.VitesseAffichee} — {position.HeureAffichee}"
                },
                Offset = new Point(-10, -10)
            };

            CarteSuivi.Markers.Add(marqueur);
        }

        if (positions.Count > 0)
        {
            var premiere = positions[0];
            CarteSuivi.Position = new PointLatLng(premiere.Latitude, premiere.Longitude);
        }
    }

    private void CentrerSurTrajet(GMapControl carte, TrajetTrace trajet)
    {
        var latitudeMin = trajet.Points.Min(point => point.Latitude);
        var latitudeMax = trajet.Points.Max(point => point.Latitude);
        var longitudeMin = trajet.Points.Min(point => point.Longitude);
        var longitudeMax = trajet.Points.Max(point => point.Longitude);

        carte.Position = new PointLatLng((latitudeMin + latitudeMax) / 2, (longitudeMin + longitudeMax) / 2);
        carte.Zoom = CalculerZoom(latitudeMin, latitudeMax, longitudeMin, longitudeMax);
    }

    private static void AjouterMarqueur(GMapControl carte, CoordonneeGps point, Color couleur, string libelle)
    {
        var marqueur = new GMapMarker(new PointLatLng(point.Latitude, point.Longitude))
        {
            Shape = new Ellipse
            {
                Width = 14,
                Height = 14,
                Fill = new SolidColorBrush(couleur),
                Stroke = Brushes.White,
                StrokeThickness = 2,
                ToolTip = $"{libelle} — {point}"
            },
            Offset = new Point(-7, -7)
        };

        carte.Markers.Add(marqueur);
    }

    /// <summary>Tracé rouge continu imposé par le cahier des charges.</summary>
    private sealed class GMapRouteRouge : GMapRoute
    {
        public GMapRouteRouge(IEnumerable<PointLatLng> points) : base(points)
        {
        }

        public override Path CreatePath(List<Point> localPath, bool addBlurEffect)
        {
            var trace = base.CreatePath(localPath, false);
            trace.Stroke = new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35));
            trace.StrokeThickness = 4;
            trace.Opacity = 1;
            return trace;
        }
    }

    private static double CalculerZoom(double latitudeMin, double latitudeMax, double longitudeMin, double longitudeMax)
    {
        var etendue = Math.Max(latitudeMax - latitudeMin, longitudeMax - longitudeMin);

        return etendue switch
        {
            > 8 => 5,
            > 4 => 6,
            > 2 => 7,
            > 1 => 8,
            > 0.5 => 9,
            > 0.2 => 10,
            > 0.08 => 11,
            _ => 12
        };
    }
}
