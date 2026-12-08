using System;
using System.Threading.Tasks;
using Vroum.Business.Services;
using Vroum.Classes;

namespace Vroum.ViewModels
{
    /// <summary>
    /// ViewModel de la fenêtre de connexion (<c>Views/LoginWindow.xaml</c>).
    /// Délègue entièrement le contrôle des identifiants à <see cref="AuthService"/> :
    /// aucune règle d'authentification n'est dupliquée dans l'interface.
    /// Bindings attendus :
    /// TextBox.Text -> <see cref="Login"/>, Button.Command -> <see cref="SeConnecterCommand"/>.
    /// Le <c>PasswordBox</c> n'accepte pas de binding : le code-behind affecte
    /// <see cref="MotDePasse"/> avant d'appeler <see cref="SeConnecterAsync"/>.
    /// </summary>
    public sealed class LoginViewModel : ObservableObject, IDisposable
    {
        private readonly AuthService _serviceAuthentification;
        private readonly bool _possedeService;
        private string _login = string.Empty;
        private string _motDePasse = string.Empty;
        private string _messageErreur = string.Empty;
        private bool _connexionEnCours;
        private bool _disposed;

        /// <summary>Construit le service d'authentification à partir de Config/config.yaml.</summary>
        public LoginViewModel()
            : this(new AuthService(), true)
        {
        }

        /// <summary>Réutilise un service existant (partagé ensuite avec le ViewModel principal).</summary>
        public LoginViewModel(AuthService serviceAuthentification)
            : this(serviceAuthentification, false)
        {
        }

        private LoginViewModel(AuthService serviceAuthentification, bool possedeService)
        {
            _serviceAuthentification = serviceAuthentification
                ?? throw new ArgumentNullException(nameof(serviceAuthentification));
            _possedeService = possedeService;

            SeConnecterCommand = new AsyncRelayCommand(SeConnecterAsync, PeutSeConnecter);
            EffacerCommand = new RelayCommand(EffacerSaisie, () => !ConnexionEnCours);
        }

        /// <summary>Émis après une authentification réussie : l'appelant ouvre la fenêtre principale.</summary>
        public event Action<Utilisateur>? ConnexionReussie;

        /// <summary>Service partagé, à transmettre au <see cref="MainViewModel"/> après connexion.</summary>
        public AuthService ServiceAuthentification
        {
            get { return _serviceAuthentification; }
        }

        /// <summary>Compte authentifié, ou <c>null</c> tant que la connexion n'a pas réussi.</summary>
        public Utilisateur? UtilisateurConnecte
        {
            get { return _serviceAuthentification.UtilisateurCourant; }
        }

        public bool EstConnecte
        {
            get { return _serviceAuthentification.EstConnecte; }
        }

        /// <summary>Identifiant saisi (binding du champ texte).</summary>
        public string Login
        {
            get { return _login; }
            set
            {
                if (SetProperty(ref _login, value ?? string.Empty))
                {
                    MessageErreur = string.Empty;
                    SeConnecterCommand.RaiseCanExecuteChanged();
                }
            }
        }

        /// <summary>
        /// Mot de passe saisi. Valeur transitoire : elle est effacée dès que la tentative
        /// est terminée et n'est jamais journalisée ni conservée.
        /// </summary>
        public string MotDePasse
        {
            get { return _motDePasse; }
            set
            {
                if (SetProperty(ref _motDePasse, value ?? string.Empty))
                {
                    MessageErreur = string.Empty;
                    SeConnecterCommand.RaiseCanExecuteChanged();
                }
            }
        }

        /// <summary>Message d'erreur à afficher ; vide si la saisie est valide.</summary>
        public string MessageErreur
        {
            get { return _messageErreur; }
            set
            {
                if (SetProperty(ref _messageErreur, value ?? string.Empty))
                {
                    OnPropertyChanged(nameof(AUneErreur));
                }
            }
        }

        public bool AUneErreur
        {
            get { return _messageErreur.Length > 0; }
        }

        /// <summary>Vrai pendant l'appel à la base (badge de chargement, champs désactivés).</summary>
        public bool ConnexionEnCours
        {
            get { return _connexionEnCours; }
            private set
            {
                if (SetProperty(ref _connexionEnCours, value))
                {
                    OnPropertyChanged(nameof(EstSaisieActive));
                    SeConnecterCommand.RaiseCanExecuteChanged();
                    EffacerCommand.RaiseCanExecuteChanged();
                }
            }
        }

        /// <summary>Inverse de <see cref="ConnexionEnCours"/>, pour <c>IsEnabled</c>.</summary>
        public bool EstSaisieActive
        {
            get { return !_connexionEnCours; }
        }

        public AsyncRelayCommand SeConnecterCommand { get; }

        public RelayCommand EffacerCommand { get; }

        /// <summary>
        /// Tente la connexion avec <see cref="Login"/> et <see cref="MotDePasse"/>.
        /// Ne lève pas d'exception : le résultat est exposé via <see cref="MessageErreur"/>,
        /// ou via l'événement <see cref="ConnexionReussie"/> en cas de succès.
        /// </summary>
        public async Task SeConnecterAsync()
        {
            if (ConnexionEnCours)
            {
                return;
            }

            MessageErreur = string.Empty;
            ConnexionEnCours = true;

            try
            {
                AuthResult resultat = await _serviceAuthentification
                    .AuthentifierAsync(Login, MotDePasse)
                    .ConfigureAwait(true);

                MotDePasse = string.Empty;

                if (!resultat.Reussi || resultat.Utilisateur == null)
                {
                    MessageErreur = resultat.Message;
                    return;
                }

                Utilisateur utilisateur = resultat.Utilisateur;
                OnPropertyChanged(nameof(UtilisateurConnecte));
                OnPropertyChanged(nameof(EstConnecte));
                ConnexionReussie?.Invoke(utilisateur);
            }
            catch (AccesRefuseException ex)
            {
                MessageErreur = ex.Message;
            }
            catch (Exception ex)
            {
                // MySQL arrêté, base absente, configuration invalide : message lisible,
                // jamais la chaîne de connexion ni le mot de passe.
                MessageErreur = ex.Message;
            }
            finally
            {
                MotDePasse = string.Empty;
                ConnexionEnCours = false;
            }
        }

        /// <summary>Raccourci pour le code-behind : fournit le mot de passe puis tente la connexion.</summary>
        public Task SeConnecterAsync(string motDePasse)
        {
            MotDePasse = motDePasse;
            return SeConnecterAsync();
        }

        private bool PeutSeConnecter()
        {
            return !ConnexionEnCours
                && !string.IsNullOrWhiteSpace(_login)
                && !string.IsNullOrEmpty(_motDePasse);
        }

        private void EffacerSaisie()
        {
            Login = string.Empty;
            MotDePasse = string.Empty;
            MessageErreur = string.Empty;
        }

        /// <summary>
        /// Libère le contexte MySQL si ce ViewModel a créé le service et qu'aucune session
        /// n'est ouverte. Après une connexion réussie, le service appartient au
        /// <see cref="MainViewModel"/> : il ne doit pas être libéré ici.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (_possedeService && !_serviceAuthentification.EstConnecte)
            {
                _serviceAuthentification.Dispose();
            }
        }
    }
}
