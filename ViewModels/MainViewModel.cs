using System;
using System.Collections.ObjectModel;
using System.Globalization;
using Vroum.Business.Services;
using Vroum.Classes;

namespace Vroum.ViewModels
{
    /// <summary>
    /// ViewModel de la fenêtre principale (<c>Views/MainWindow.xaml</c>) : identité de
    /// l'utilisateur connecté, habilitations exposées pour le menu, et centre de
    /// notifications (lu / non lu).
    /// Les droits ne sont pas seulement masqués dans l'interface : toute opération
    /// sensible les revérifie dans la couche métier via <see cref="AuthService"/>.
    /// </summary>
    public sealed class MainViewModel : ObservableObject
    {
        private readonly AuthService _serviceAuthentification;
        private Utilisateur? _utilisateur;
        private string _messageStatut = string.Empty;
        private int _notificationsNonLues;
        private string _filtreNotifications = string.Empty;
        private bool _chargementEnCours;

        /// <summary>Construit le ViewModel avec la session déjà ouverte par <see cref="LoginViewModel"/>.</summary>
        public MainViewModel(AuthService serviceAuthentification)
        {
            _serviceAuthentification = serviceAuthentification
                ?? throw new ArgumentNullException(nameof(serviceAuthentification));

            RafraichirNotificationsCommand = new RelayCommand(ChargerNotifications, PeutUtiliserNotifications);
            MarquerLueCommand = new RelayCommand(MarquerLue, PeutUtiliserNotifications);
            MarquerToutesLuesCommand = new RelayCommand(MarquerToutesLues, PeutUtiliserNotifications);
            DeconnexionCommand = new RelayCommand(SeDeconnecter);

            // Après la création des commandes : Initialiser active leurs conditions d'exécution.
            if (_serviceAuthentification.UtilisateurCourant != null)
            {
                Initialiser(_serviceAuthentification.UtilisateurCourant);
            }
        }

        /// <summary>Construit le ViewModel et ouvre immédiatement la session indiquée.</summary>
        public MainViewModel(AuthService serviceAuthentification, Utilisateur utilisateur)
            : this(serviceAuthentification)
        {
            Initialiser(utilisateur);
        }

        /// <summary>Émis quand la session est fermée : l'appelant réaffiche la fenêtre de connexion.</summary>
        public event Action? DeconnexionDemandee;

        // ---------------------------------------------------------------------
        // Session
        // ---------------------------------------------------------------------

        /// <summary>Compte dont les droits pilotent l'interface, ou <c>null</c> hors session.</summary>
        public Utilisateur? Utilisateur
        {
            get { return _utilisateur; }
            private set { SetProperty(ref _utilisateur, value); }
        }

        public bool EstConnecte
        {
            get { return _utilisateur != null; }
        }

        /// <summary>Nom affiché dans l'en-tête (« Prénom Nom »).</summary>
        public string NomUtilisateur
        {
            get { return _utilisateur?.NomComplet ?? "Invité"; }
        }

        /// <summary>Libellé du rôle affiché (« Agent », « Comptable », « Administrateur »).</summary>
        public string LibelleRole
        {
            get { return _utilisateur == null ? "-" : Roles.Libelle(_utilisateur.Role); }
        }

        /// <summary>Initiales pour l'avatar (2 lettres au maximum).</summary>
        public string Initiales
        {
            get
            {
                if (_utilisateur == null)
                {
                    return "?";
                }

                string prenom = _utilisateur.Prenom.Trim();
                string nom = _utilisateur.Nom.Trim();
                string premier = prenom.Length > 0 ? prenom.Substring(0, 1) : nom.Substring(0, 1);
                string second = nom.Length > 0 ? nom.Substring(0, 1) : string.Empty;
                return string.Concat(premier, second).ToUpperInvariant();
            }
        }

        /// <summary>Ouvre la session du ViewModel (appelé après une connexion réussie).</summary>
        public void Initialiser(Utilisateur utilisateur)
        {
            if (utilisateur == null)
            {
                throw new ArgumentNullException(nameof(utilisateur));
            }

            Utilisateur = utilisateur;
            MessageStatut = string.Empty;

            // Nom vide : toutes les propriétés (droits compris) sont réévaluées par WPF.
            OnPropertyChanged(string.Empty);
            RafraichirNotificationsCommand.RaiseCanExecuteChanged();
            MarquerLueCommand.RaiseCanExecuteChanged();
            MarquerToutesLuesCommand.RaiseCanExecuteChanged();

            ChargerNotifications();
        }

        /// <summary>Ferme la session et prévient l'appelant.</summary>
        public void SeDeconnecter()
        {
            _serviceAuthentification.Deconnecter();
            Utilisateur = null;
            Notifications.Clear();
            NotificationsNonLues = 0;
            MessageStatut = string.Empty;

            OnPropertyChanged(string.Empty);
            RafraichirNotificationsCommand.RaiseCanExecuteChanged();
            MarquerLueCommand.RaiseCanExecuteChanged();
            MarquerToutesLuesCommand.RaiseCanExecuteChanged();

            DeconnexionDemandee?.Invoke();
        }

        /// <summary>Contrôle qu'une action est autorisée pour le compte connecté.</summary>
        /// <exception cref="AccesRefuseException">Compte absent, désactivé ou non habilité.</exception>
        public void ExigerHabilitation(Habilitation habilitation)
        {
            AuthService.VerifierHabilitation(_utilisateur, habilitation);
        }

        private bool Possede(Habilitation habilitation)
        {
            return _utilisateur != null && _utilisateur.Possede(habilitation);
        }

        // ---------------------------------------------------------------------
        // Habilitations exposées au menu (IsEnabled / Visibility)
        // ---------------------------------------------------------------------

        public bool PeutGererVoyages
        {
            get { return Possede(Habilitation.GererVoyages); }
        }

        public bool PeutGererDeparts
        {
            get { return Possede(Habilitation.GererDeparts); }
        }

        public bool PeutGererReservations
        {
            get { return Possede(Habilitation.GererReservations); }
        }

        public bool PeutGererClients
        {
            get { return Possede(Habilitation.GererClients); }
        }

        public bool PeutGererLocations
        {
            get { return Possede(Habilitation.GererLocations); }
        }

        public bool PeutGererFlotte
        {
            get { return Possede(Habilitation.GererFlotte); }
        }

        public bool PeutConsulterCarte
        {
            get { return Possede(Habilitation.ConsulterCarte); }
        }

        public bool PeutGererPaiements
        {
            get { return Possede(Habilitation.GererPaiements); }
        }

        public bool PeutGererFactures
        {
            get { return Possede(Habilitation.GererFactures); }
        }

        public bool PeutGererRemboursements
        {
            get { return Possede(Habilitation.GererRemboursements); }
        }

        public bool PeutConsulterStatistiques
        {
            get { return Possede(Habilitation.ConsulterStatistiques); }
        }

        /// <summary>Gestion des comptes : réservée à l'administrateur.</summary>
        public bool PeutGererComptes
        {
            get { return Possede(Habilitation.GererComptes); }
        }

        public bool PeutGererNotifications
        {
            get { return Possede(Habilitation.GererNotifications); }
        }

        /// <summary>Comptable et administrateur : onglet comptabilité / tableau de bord.</summary>
        public bool PeutAccederComptabilite
        {
            get { return PeutGererPaiements || PeutGererFactures || PeutGererRemboursements; }
        }

        // ---------------------------------------------------------------------
        // Notifications internes
        // ---------------------------------------------------------------------

        /// <summary>Notifications du compte connecté, les plus récentes d'abord.</summary>
        public ObservableCollection<Notification> Notifications { get; } = new ObservableCollection<Notification>();

        /// <summary>Nombre de notifications non lues (badge du centre d'alertes).</summary>
        public int NotificationsNonLues
        {
            get { return _notificationsNonLues; }
            private set
            {
                if (SetProperty(ref _notificationsNonLues, value))
                {
                    OnPropertyChanged(nameof(ADesNotificationsNonLues));
                    OnPropertyChanged(nameof(BadgeNotifications));
                }
            }
        }

        public bool ADesNotificationsNonLues
        {
            get { return _notificationsNonLues > 0; }
        }

        /// <summary>Texte du badge, plafonné à « 99+ ».</summary>
        public string BadgeNotifications
        {
            get
            {
                return _notificationsNonLues > 99
                    ? "99+"
                    : _notificationsNonLues.ToString(CultureInfo.InvariantCulture);
            }
        }

        /// <summary>Filtre libre appliqué côté affichage (titre ou message).</summary>
        public string FiltreNotifications
        {
            get { return _filtreNotifications; }
            set { SetProperty(ref _filtreNotifications, value ?? string.Empty); }
        }

        /// <summary>Message d'information ou d'erreur affiché en bas de la fenêtre.</summary>
        public string MessageStatut
        {
            get { return _messageStatut; }
            private set
            {
                if (SetProperty(ref _messageStatut, value ?? string.Empty))
                {
                    OnPropertyChanged(nameof(AUnMessageStatut));
                }
            }
        }

        public bool AUnMessageStatut
        {
            get { return _messageStatut.Length > 0; }
        }

        /// <summary>Vrai pendant un accès base (indicateur de chargement).</summary>
        public bool ChargementEnCours
        {
            get { return _chargementEnCours; }
            private set
            {
                if (SetProperty(ref _chargementEnCours, value))
                {
                    OnPropertyChanged(nameof(EstInterfaceActive));
                    RafraichirNotificationsCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public bool EstInterfaceActive
        {
            get { return !_chargementEnCours; }
        }

        public RelayCommand RafraichirNotificationsCommand { get; }

        /// <summary>Paramètre attendu : la <see cref="Notification"/> sélectionnée.</summary>
        public RelayCommand MarquerLueCommand { get; }

        public RelayCommand MarquerToutesLuesCommand { get; }

        public RelayCommand DeconnexionCommand { get; }

        /// <summary>
        /// Recharge les notifications depuis la base (un utilisateur ne voit que les siennes,
        /// filtrage appliqué par <see cref="AuthService"/>).
        /// </summary>
        public void ChargerNotifications()
        {
            if (_utilisateur == null || _chargementEnCours)
            {
                return;
            }

            ChargementEnCours = true;
            try
            {
                Notifications.Clear();
                foreach (Notification notification in _serviceAuthentification.ListerNotifications(_utilisateur))
                {
                    Notifications.Add(notification);
                }

                NotificationsNonLues = _serviceAuthentification.CompterNotificationsNonLues(_utilisateur);
                MessageStatut = string.Empty;
            }
            catch (AccesRefuseException ex)
            {
                Notifications.Clear();
                NotificationsNonLues = 0;
                MessageStatut = ex.Message;
            }
            catch (Exception ex)
            {
                MessageStatut = string.Concat("Notifications indisponibles : ", ex.Message);
            }
            finally
            {
                ChargementEnCours = false;
            }
        }

        private bool PeutUtiliserNotifications()
        {
            return _utilisateur != null && !_chargementEnCours && _utilisateur.Possede(Habilitation.GererNotifications);
        }

        private void MarquerLue(object? parametre)
        {
            if (_utilisateur == null || parametre is not Notification notification || notification.EstLue)
            {
                return;
            }

            try
            {
                _serviceAuthentification.MarquerNotificationLue(_utilisateur, notification.Id);
                ChargerNotifications();
            }
            catch (Exception ex)
            {
                MessageStatut = string.Concat("Impossible de marquer la notification : ", ex.Message);
            }
        }

        private void MarquerToutesLues()
        {
            if (_utilisateur == null)
            {
                return;
            }

            try
            {
                int modifiees = _serviceAuthentification.MarquerToutesNotificationsLues(_utilisateur);
                ChargerNotifications();
                MessageStatut = modifiees == 0
                    ? "Aucune notification non lue."
                    : string.Concat(modifiees, " notification(s) marquée(s) comme lue(s).");
            }
            catch (Exception ex)
            {
                MessageStatut = string.Concat("Impossible de mettre à jour les notifications : ", ex.Message);
            }
        }
    }
}
