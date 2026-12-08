using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Vroum.ViewModels
{
    /// <summary>
    /// Base des ViewModels : notification des changements de propriétés pour le binding WPF.
    /// </summary>
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Signale qu'une propriété a changé (nom vide = toutes les propriétés).</summary>
        protected void OnPropertyChanged([CallerMemberName] string? nomPropriete = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomPropriete));
        }

        /// <summary>Affecte le champ et notifie uniquement si la valeur change.</summary>
        protected bool SetProperty<T>(
            ref T champ,
            T valeur,
            [CallerMemberName] string? nomPropriete = null)
        {
            if (Equals(champ, valeur))
            {
                return false;
            }

            champ = valeur;
            OnPropertyChanged(nomPropriete);
            return true;
        }
    }

    /// <summary>
    /// Commande synchrone utilisable dans un binding WPF (<c>Command="{Binding ...}"</c>).
    /// </summary>
    public sealed class RelayCommand : ICommand
    {
        private readonly Action<object?> _executer;
        private readonly Func<object?, bool>? _peutExecuter;

        /// <summary>Commande sans paramètre.</summary>
        public RelayCommand(Action executer, Func<bool>? peutExecuter = null)
        {
            if (executer == null)
            {
                throw new ArgumentNullException(nameof(executer));
            }

            _executer = _ => executer();
            _peutExecuter = peutExecuter == null ? null : new Func<object?, bool>(_ => peutExecuter());
        }

        /// <summary>Commande recevant le paramètre du binding (ex. l'élément sélectionné).</summary>
        public RelayCommand(Action<object?> executer, Func<bool>? peutExecuter = null)
        {
            _executer = executer ?? throw new ArgumentNullException(nameof(executer));
            _peutExecuter = peutExecuter == null ? null : new Func<object?, bool>(_ => peutExecuter());
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parametre)
        {
            return _peutExecuter == null || _peutExecuter(parametre);
        }

        public void Execute(object? parametre)
        {
            if (CanExecute(parametre))
            {
                _executer(parametre);
            }
        }

        /// <summary>Force WPF à réévaluer <see cref="CanExecute"/>.</summary>
        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Commande asynchrone : désactivée pendant l'exécution pour empêcher les doubles clics.
    /// </summary>
    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _executer;
        private readonly Func<bool>? _peutExecuter;
        private bool _enCours;

        public AsyncRelayCommand(Func<Task> executer, Func<bool>? peutExecuter = null)
        {
            _executer = executer ?? throw new ArgumentNullException(nameof(executer));
            _peutExecuter = peutExecuter;
        }

        public event EventHandler? CanExecuteChanged;

        /// <summary>Vrai tant que la tâche n'est pas terminée.</summary>
        public bool EnCours
        {
            get { return _enCours; }
        }

        /// <summary>Traitement optionnel des exceptions non gérées par la commande.</summary>
        public Action<Exception>? SurErreur { get; set; }

        public bool CanExecute(object? parametre)
        {
            return !_enCours && (_peutExecuter == null || _peutExecuter());
        }

        public async void Execute(object? parametre)
        {
            if (!CanExecute(parametre))
            {
                return;
            }

            _enCours = true;
            RaiseCanExecuteChanged();
            try
            {
                await _executer();
            }
            catch (Exception ex)
            {
                if (SurErreur == null)
                {
                    throw;
                }

                SurErreur(ex);
            }
            finally
            {
                _enCours = false;
                RaiseCanExecuteChanged();
            }
        }

        /// <summary>Force WPF à réévaluer <see cref="CanExecute"/>.</summary>
        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
