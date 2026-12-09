using System.Windows.Controls;
using Vroum.ViewModels;

namespace Vroum.Views;

/// <summary>Vue du tableau de bord statistique.</summary>
public partial class DashboardView : UserControl
{
    private bool _charge;

    public DashboardView()
    {
        InitializeComponent();
        Loaded += OnChargement;
    }

    private async void OnChargement(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_charge || DataContext is not DashboardViewModel modele)
        {
            return;
        }

        _charge = true;
        await modele.InitialiserAsync();
    }
}
