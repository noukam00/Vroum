using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Vroum.ViewModels;

/// <summary>Base commune des ViewModels : notification des changements de propriété.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? nomPropriete = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomPropriete));

    protected bool SetProperty<T>(ref T champ, T valeur, [CallerMemberName] string? nomPropriete = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur))
        {
            return false;
        }

        champ = valeur;
        OnPropertyChanged(nomPropriete);
        return true;
    }
}

/// <summary>Commande synchrone simple.</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action _execution;
    private readonly Func<bool>? _condition;

    public RelayCommand(Action execution, Func<bool>? condition = null)
    {
        _execution = execution;
        _condition = condition;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parametre) => _condition?.Invoke() ?? true;

    public void Execute(object? parametre) => _execution();

    public void RafraichirEtat() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>Commande asynchrone qui bloque les exécutions simultanées.</summary>
public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execution;
    private readonly Func<bool>? _condition;
    private bool _enCours;

    public AsyncRelayCommand(Func<Task> execution, Func<bool>? condition = null)
    {
        _execution = execution;
        _condition = condition;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parametre) => !_enCours && (_condition?.Invoke() ?? true);

    public async void Execute(object? parametre)
    {
        if (!CanExecute(parametre))
        {
            return;
        }

        _enCours = true;
        RafraichirEtat();

        try
        {
            await _execution();
        }
        finally
        {
            _enCours = false;
            RafraichirEtat();
        }
    }

    public void RafraichirEtat() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
