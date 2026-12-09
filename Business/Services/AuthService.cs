using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Vroum.Classes;
using Vroum.Data;

namespace Vroum.Business.Services
{
    /// <summary>
    /// Levée lorsqu'une opération sensible est tentée sans l'habilitation requise,
    /// sans utilisateur connecté ou avec un compte désactivé.
    /// </summary>
    public sealed class AccesRefuseException : Exception
    {
        public AccesRefuseException(string message)
            : base(message)
        {
        }

        public AccesRefuseException(string message, Habilitation habilitationRequise)
            : base(message)
        {
            HabilitationRequise = habilitationRequise;
        }

        /// <summary>Habilitation qui manquait pour effectuer l'action.</summary>
        public Habilitation HabilitationRequise { get; }
    }

    /// <summary>
    /// Résultat d'une tentative d'authentification.
    /// </summary>
    public sealed class AuthResult
    {
        private AuthResult(bool reussi, string message, Utilisateur? utilisateur)
        {
            Reussi = reussi;
            Message = message;
            Utilisateur = utilisateur;
        }

        public bool Reussi { get; }

        public string Message { get; }

        /// <summary>Compte authentifié (null en cas d'échec).</summary>
        public Utilisateur? Utilisateur { get; }

        internal static AuthResult Reussite(Utilisateur utilisateur)
        {
            return new AuthResult(true, string.Concat("Bienvenue ", utilisateur.NomComplet, "."), utilisateur);
        }

        internal static AuthResult Echec(string message)
        {
            return new AuthResult(false, message, null);
        }
    }

    /// <summary>
    /// Hachage et vérification des mots de passe (PBKDF2-HMAC-SHA256, sel aléatoire).
    /// Le format stocké est <c>PBKDF2-SHA256$iterations$sel_base64$empreinte_base64</c>
    /// (environ 90 caractères, compatible avec <c>utilisateurs.mot_de_passe VARCHAR(255)</c>).
    /// </summary>
    public static class PasswordHasher
    {
        private const string Prefixe = "PBKDF2-SHA256";
        private const int IterationsParDefaut = 600_000;
        private const int TailleSel = 16;
        private const int TailleCle = 32;
        private const int IterationsMaxAcceptees = 2_000_000;

        /// <summary>Calcule une empreinte salée et itérée du mot de passe.</summary>
        public static string Hacher(string motDePasse)
        {
            if (string.IsNullOrEmpty(motDePasse))
            {
                throw new ArgumentException("Le mot de passe ne peut pas être vide.", nameof(motDePasse));
            }

            byte[] sel = RandomNumberGenerator.GetBytes(TailleSel);
            byte[] cle = Rfc2898DeriveBytes.Pbkdf2(
                motDePasse, sel, IterationsParDefaut, HashAlgorithmName.SHA256, TailleCle);

            return string.Concat(
                Prefixe, "$",
                IterationsParDefaut.ToString(CultureInfo.InvariantCulture), "$",
                Convert.ToBase64String(sel), "$",
                Convert.ToBase64String(cle));
        }

        /// <summary>
        /// Vérifie un mot de passe en temps constant. Renvoie <c>false</c> (sans exception)
        /// si l'empreinte stockée est absente ou mal formée.
        /// </summary>
        public static bool Verifier(string? motDePasse, string? empreinteStockee)
        {
            if (string.IsNullOrEmpty(motDePasse) || string.IsNullOrEmpty(empreinteStockee))
            {
                return false;
            }

            string[] parties = empreinteStockee.Split('$');
            if (parties.Length != 4 || !string.Equals(parties[0], Prefixe, StringComparison.Ordinal))
            {
                return false;
            }

            if (!int.TryParse(parties[1], NumberStyles.None, CultureInfo.InvariantCulture, out int iterations)
                || iterations < 1
                || iterations > IterationsMaxAcceptees)
            {
                return false;
            }

            try
            {
                byte[] sel = Convert.FromBase64String(parties[2]);
                byte[] attendue = Convert.FromBase64String(parties[3]);
                if (sel.Length == 0 || attendue.Length == 0)
                {
                    return false;
                }

                byte[] calculee = Rfc2898DeriveBytes.Pbkdf2(
                    motDePasse, sel, iterations, HashAlgorithmName.SHA256, attendue.Length);

                return CryptographicOperations.FixedTimeEquals(calculee, attendue);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Authentification, habilitations, gestion des comptes (administrateur) et
    /// notifications internes. Toutes les opérations sensibles vérifient les droits
    /// ici, dans la couche métier, et non seulement dans l'interface.
    /// </summary>
    public sealed class AuthService : IDisposable
    {
        private const string MessageIdentifiantsInvalides = "Identifiant ou mot de passe incorrect.";

        private const string SelectUtilisateurs =
            "SELECT id_utilisateur, nom, prenom, email, login, mot_de_passe, role, est_actif, date_creation FROM utilisateurs";

        private const string SelectNotifications =
            "SELECT id_notification, id_utilisateur, titre, message, type_alerte, est_lue, date_creation FROM notifications";

        private static string? _empreinteFactice;

        private readonly MySqlDbContext _db;
        private readonly bool _ownsDb;

        /// <summary>Crée le service avec son propre contexte (Config/config.yaml).</summary>
        public AuthService()
            : this(new MySqlDbContext(), true)
        {
        }

        /// <summary>Crée le service sur un contexte existant (partagé avec d'autres services).</summary>
        public AuthService(MySqlDbContext db)
            : this(db, false)
        {
        }

        private AuthService(MySqlDbContext db, bool ownsDb)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _ownsDb = ownsDb;
        }

        /// <summary>Compte authentifié sur cette instance, ou null.</summary>
        public Utilisateur? UtilisateurCourant { get; private set; }

        public bool EstConnecte
        {
            get { return UtilisateurCourant != null; }
        }

        /// <summary>Calcule l'empreinte d'un mot de passe (création, réinitialisation).</summary>
        public static string HacherMotDePasse(string motDePasse)
        {
            return PasswordHasher.Hacher(motDePasse);
        }

        /// <summary>Vérifie un mot de passe contre une empreinte stockée.</summary>
        public static bool VerifierMotDePasse(string motDePasse, string empreinte)
        {
            return PasswordHasher.Verifier(motDePasse, empreinte);
        }

        // ---------------------------------------------------------------------
        // Authentification
        // ---------------------------------------------------------------------

        /// <summary>
        /// Contrôle les identifiants, l'état du compte, puis mémorise la session.
        /// Ne lève pas d'exception : le résultat porte le message à afficher.
        /// </summary>
        public AuthResult Authentifier(string login, string? motDePasse)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(motDePasse))
            {
                return AuthResult.Echec("Identifiant et mot de passe obligatoires.");
            }

            Utilisateur? candidat = ChargerParLogin(login.Trim());
            if (candidat == null)
            {
                // Coût constant : évite de révéler l'existence d'un identifiant par le temps.
                PasswordHasher.Verifier(motDePasse, EmpreinteFactice());
                return AuthResult.Echec(MessageIdentifiantsInvalides);
            }

            if (!PasswordHasher.Verifier(motDePasse, candidat.MotDePasseHash))
            {
                return AuthResult.Echec(MessageIdentifiantsInvalides);
            }

            if (!candidat.EstActif)
            {
                return AuthResult.Echec("Ce compte est désactivé. Contactez un administrateur.");
            }

            UtilisateurCourant = candidat;
            return AuthResult.Reussite(candidat);
        }

        /// <summary>Version asynchrone de <see cref="Authentifier"/>.</summary>
        public async Task<AuthResult> AuthentifierAsync(
            string login, string? motDePasse, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(motDePasse))
            {
                return AuthResult.Echec("Identifiant et mot de passe obligatoires.");
            }

            Utilisateur? candidat = await ChargerParLoginAsync(login.Trim(), cancellationToken).ConfigureAwait(false);
            if (candidat == null)
            {
                PasswordHasher.Verifier(motDePasse, EmpreinteFactice());
                return AuthResult.Echec(MessageIdentifiantsInvalides);
            }

            if (!PasswordHasher.Verifier(motDePasse, candidat.MotDePasseHash))
            {
                return AuthResult.Echec(MessageIdentifiantsInvalides);
            }

            if (!candidat.EstActif)
            {
                return AuthResult.Echec("Ce compte est désactivé. Contactez un administrateur.");
            }

            UtilisateurCourant = candidat;
            return AuthResult.Reussite(candidat);
        }

        /// <summary>Ferme la session en mémoire (aucune donnée de session en base).</summary>
        public void Deconnecter()
        {
            UtilisateurCourant = null;
        }

        // ---------------------------------------------------------------------
        // Habilitations
        // ---------------------------------------------------------------------

        /// <summary>
        /// Vérifie qu'un utilisateur possède l'habilitation demandée. À appeler au début
        /// de toute opération sensible (voyages, paiements, comptes, ...).
        /// </summary>
        /// <exception cref="AccesRefuseException">Utilisateur absent, désactivé ou non habilité.</exception>
        public static void VerifierHabilitation(Utilisateur? utilisateur, Habilitation requise)
        {
            if (utilisateur == null)
            {
                throw new AccesRefuseException("Action refusée : aucun utilisateur connecté.");
            }

            if (!utilisateur.EstActif)
            {
                throw new AccesRefuseException("Action refusée : ce compte est désactivé.");
            }

            if (!utilisateur.Possede(requise))
            {
                throw new AccesRefuseException(
                    string.Concat(
                        "Action refusée : le rôle ", Roles.Libelle(utilisateur.Role),
                        " ne permet pas cette opération."),
                    requise);
            }
        }

        /// <summary>Vérifie une habilitation pour l'utilisateur connecté sur ce service.</summary>
        public void ExigerHabilitation(Habilitation requise)
        {
            VerifierHabilitation(UtilisateurCourant, requise);
        }

        /// <summary>
        /// Contrôle l'habilitation puis recharge le compte depuis la base : un rôle ou un
        /// état modifié entre-temps est ainsi pris en compte.
        /// </summary>
        private Utilisateur ExigerHabilitationVerifiee(Utilisateur? acteur, Habilitation requise)
        {
            VerifierHabilitation(acteur, requise);

            Utilisateur? frais = ChargerParId(acteur!.Id);
            if (frais == null || !frais.EstActif)
            {
                throw new AccesRefuseException("Action refusée : ce compte n'existe plus ou est désactivé.");
            }

            VerifierHabilitation(frais, requise);
            return frais;
        }

        private Utilisateur ExigerAdministrateur(Utilisateur? acteur)
        {
            return ExigerHabilitationVerifiee(acteur, Habilitation.GererComptes);
        }

        // ---------------------------------------------------------------------
        // Comptes utilisateurs (CRUD réservé à l'administrateur)
        // ---------------------------------------------------------------------

        /// <summary>
        /// Crée le tout premier administrateur (amorçage d'une base vide).
        /// Refuse dès qu'un administrateur actif existe.
        /// </summary>
        public Utilisateur CreerAdministrateurInitial(
            string nom, string prenom, string email, string login, string motDePasse)
        {
            if (CompterAdministrateursActifs() > 0)
            {
                throw new InvalidOperationException(
                    "Un administrateur actif existe déjà : la création des comptes passe par AuthService.CreerUtilisateur.");
            }

            return InsererUtilisateur(nom, prenom, email, login, motDePasse, RoleUtilisateur.Administrateur);
        }

        /// <summary>Crée un compte du personnel (administrateur uniquement).</summary>
        public Utilisateur CreerUtilisateur(
            Utilisateur acteur,
            string nom,
            string prenom,
            string email,
            string login,
            string motDePasse,
            RoleUtilisateur role)
        {
            ExigerAdministrateur(acteur);
            return InsererUtilisateur(nom, prenom, email, login, motDePasse, role);
        }

        /// <summary>Modifie l'identité d'un compte (administrateur uniquement).</summary>
        public void ModifierUtilisateur(
            Utilisateur acteur, int idUtilisateur, string nom, string prenom, string email)
        {
            ExigerAdministrateur(acteur);

            nom = Nettoyer(nom);
            prenom = Nettoyer(prenom);
            email = Nettoyer(email);
            ValiderIdentite(nom, prenom, email, "login-inchange");

            if (ChargerParId(idUtilisateur) == null)
            {
                throw new ArgumentException("Le compte à modifier est introuvable.", nameof(idUtilisateur));
            }

            _db.Open();
            try
            {
                using MySqlCommand cmd = new MySqlCommand(
                    "UPDATE utilisateurs SET nom = @nom, prenom = @prenom, email = @email WHERE id_utilisateur = @id;",
                    _db.Connection);
                cmd.Parameters.AddWithValue("@nom", nom);
                cmd.Parameters.AddWithValue("@prenom", prenom);
                cmd.Parameters.AddWithValue("@email", email);
                cmd.Parameters.AddWithValue("@id", idUtilisateur);
                cmd.ExecuteNonQuery();
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                throw new InvalidOperationException("Un autre compte utilise déjà cette adresse email.", ex);
            }
        }

        /// <summary>
        /// Change le rôle d'un compte (administrateur uniquement). Un administrateur ne
        /// peut ni se rétrograder lui-même ni supprimer le dernier administrateur actif.
        /// </summary>
        public void ChangerRole(Utilisateur acteur, int idUtilisateur, RoleUtilisateur nouveauRole)
        {
            Utilisateur administrateur = ExigerAdministrateur(acteur);

            Utilisateur? cible = ChargerParId(idUtilisateur);
            if (cible == null)
            {
                throw new ArgumentException("Le compte est introuvable.", nameof(idUtilisateur));
            }

            if (idUtilisateur == administrateur.Id && nouveauRole != RoleUtilisateur.Administrateur)
            {
                throw new InvalidOperationException(
                    "Vous ne pouvez pas retirer votre propre rôle administrateur.");
            }

            if (cible.Role == RoleUtilisateur.Administrateur
                && cible.EstActif
                && nouveauRole != RoleUtilisateur.Administrateur
                && CompterAdministrateursActifs() <= 1)
            {
                throw new InvalidOperationException(
                    "Impossible de modifier le rôle du dernier administrateur actif.");
            }

            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                "UPDATE utilisateurs SET role = @role WHERE id_utilisateur = @id;", _db.Connection);
            cmd.Parameters.AddWithValue("@role", Roles.VersBase(nouveauRole));
            cmd.Parameters.AddWithValue("@id", idUtilisateur);
            cmd.ExecuteNonQuery();
        }

        /// <summary>Active ou suspend l'accès d'un compte (administrateur uniquement).</summary>
        public void DefinirActivation(Utilisateur acteur, int idUtilisateur, bool actif)
        {
            Utilisateur administrateur = ExigerAdministrateur(acteur);

            Utilisateur? cible = ChargerParId(idUtilisateur);
            if (cible == null)
            {
                throw new ArgumentException("Le compte est introuvable.", nameof(idUtilisateur));
            }

            if (idUtilisateur == administrateur.Id && !actif)
            {
                throw new InvalidOperationException("Vous ne pouvez pas désactiver votre propre compte.");
            }

            if (!actif
                && cible.Role == RoleUtilisateur.Administrateur
                && cible.EstActif
                && CompterAdministrateursActifs() <= 1)
            {
                throw new InvalidOperationException(
                    "Impossible de désactiver le dernier administrateur actif.");
            }

            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                "UPDATE utilisateurs SET est_actif = @actif WHERE id_utilisateur = @id;", _db.Connection);
            cmd.Parameters.AddWithValue("@actif", actif);
            cmd.Parameters.AddWithValue("@id", idUtilisateur);
            cmd.ExecuteNonQuery();
        }

        public void Activer(Utilisateur acteur, int idUtilisateur)
        {
            DefinirActivation(acteur, idUtilisateur, true);
        }

        public void Desactiver(Utilisateur acteur, int idUtilisateur)
        {
            DefinirActivation(acteur, idUtilisateur, false);
        }

        /// <summary>Réinitialise le mot de passe d'un compte (administrateur uniquement).</summary>
        public void ReinitialiserMotDePasse(Utilisateur acteur, int idUtilisateur, string nouveauMotDePasse)
        {
            ExigerAdministrateur(acteur);
            ValiderMotDePasse(nouveauMotDePasse);

            if (ChargerParId(idUtilisateur) == null)
            {
                throw new ArgumentException("Le compte est introuvable.", nameof(idUtilisateur));
            }

            string empreinte = PasswordHasher.Hacher(nouveauMotDePasse);
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                "UPDATE utilisateurs SET mot_de_passe = @hash WHERE id_utilisateur = @id;", _db.Connection);
            cmd.Parameters.AddWithValue("@hash", empreinte);
            cmd.Parameters.AddWithValue("@id", idUtilisateur);
            cmd.ExecuteNonQuery();
        }

        /// <summary>Liste tous les comptes (administrateur uniquement).</summary>
        public IReadOnlyList<Utilisateur> ListerUtilisateurs(Utilisateur acteur)
        {
            ExigerAdministrateur(acteur);

            List<Utilisateur> comptes = new List<Utilisateur>();
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                string.Concat(SelectUtilisateurs, " ORDER BY nom, prenom, login;"), _db.Connection);
            using MySqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                comptes.Add(LireUtilisateur(reader));
            }

            return comptes;
        }

        /// <summary>Lit un compte par identifiant (administrateur uniquement).</summary>
        public Utilisateur? ObtenirUtilisateur(Utilisateur acteur, int idUtilisateur)
        {
            ExigerAdministrateur(acteur);
            return ChargerParId(idUtilisateur);
        }

        // ---------------------------------------------------------------------
        // Notifications internes (chacun ne voit que les siennes)
        // ---------------------------------------------------------------------

        /// <summary>Notifications du compte, les plus récentes d'abord.</summary>
        public IReadOnlyList<Notification> ListerNotifications(Utilisateur acteur, bool nonLuesSeulement = false)
        {
            VerifierAccesNotifications(acteur);

            string sql = string.Concat(
                SelectNotifications,
                " WHERE id_utilisateur = @id",
                nonLuesSeulement ? " AND est_lue = FALSE" : string.Empty,
                " ORDER BY date_creation DESC, id_notification DESC;");

            List<Notification> notifications = new List<Notification>();
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(sql, _db.Connection);
            cmd.Parameters.AddWithValue("@id", acteur.Id);
            using MySqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                notifications.Add(LireNotification(reader));
            }

            return notifications;
        }

        /// <summary>Nombre de notifications non lues du compte (badge du centre d'alertes).</summary>
        public int CompterNotificationsNonLues(Utilisateur acteur)
        {
            VerifierAccesNotifications(acteur);

            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM notifications WHERE id_utilisateur = @id AND est_lue = FALSE;",
                _db.Connection);
            cmd.Parameters.AddWithValue("@id", acteur.Id);
            return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        /// <summary>Marque une notification comme lue (uniquement la sienne).</summary>
        public void MarquerNotificationLue(Utilisateur acteur, int idNotification)
        {
            DefinirLectureNotification(acteur, idNotification, true);
        }

        /// <summary>Marque une notification comme non lue.</summary>
        public void MarquerNotificationNonLue(Utilisateur acteur, int idNotification)
        {
            DefinirLectureNotification(acteur, idNotification, false);
        }

        /// <summary>Marque toutes les notifications du compte comme lues ; renvoie le nombre modifié.</summary>
        public int MarquerToutesNotificationsLues(Utilisateur acteur)
        {
            VerifierAccesNotifications(acteur);

            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                "UPDATE notifications SET est_lue = TRUE WHERE id_utilisateur = @id AND est_lue = FALSE;",
                _db.Connection);
            cmd.Parameters.AddWithValue("@id", acteur.Id);
            return cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Crée une notification interne pour un membre du personnel.
        /// </summary>
        public Notification CreerNotification(
            Utilisateur acteur,
            int idDestinataire,
            string titre,
            string message,
            TypeAlerte type)
        {
            VerifierAccesNotifications(acteur);

            titre = Nettoyer(titre);
            message = (message ?? string.Empty).Trim();

            if (titre.Length == 0 || titre.Length > 150)
            {
                throw new ArgumentException("Le titre est obligatoire (150 caractères maximum).", nameof(titre));
            }

            if (message.Length == 0)
            {
                throw new ArgumentException("Le message est obligatoire.", nameof(message));
            }

            if (!CompteExiste(idDestinataire))
            {
                throw new ArgumentException("Le destinataire de la notification est introuvable.", nameof(idDestinataire));
            }

            _db.Open();
            int id;
            using (MySqlCommand cmd = new MySqlCommand(
                "INSERT INTO notifications (id_utilisateur, titre, message, type_alerte, est_lue) " +
                "VALUES (@destinataire, @titre, @message, @type, FALSE); SELECT LAST_INSERT_ID();",
                _db.Connection))
            {
                cmd.Parameters.AddWithValue("@destinataire", idDestinataire);
                cmd.Parameters.AddWithValue("@titre", titre);
                cmd.Parameters.AddWithValue("@message", message);
                cmd.Parameters.AddWithValue("@type", TypesAlerte.VersBase(type));
                id = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            return ChargerNotification(id)
                ?? throw new InvalidOperationException("La notification a été créée mais reste introuvable en base.");
        }

        // ---------------------------------------------------------------------
        // Aides privées
        // ---------------------------------------------------------------------

        private static string EmpreinteFactice()
        {
            return _empreinteFactice ??= PasswordHasher.Hacher("empreinte-factice-pour-temps-constant");
        }

        private Utilisateur InsererUtilisateur(
            string nom,
            string prenom,
            string email,
            string login,
            string motDePasse,
            RoleUtilisateur role)
        {
            nom = Nettoyer(nom);
            prenom = Nettoyer(prenom);
            email = Nettoyer(email);
            login = Nettoyer(login);

            ValiderIdentite(nom, prenom, email, login);
            ValiderMotDePasse(motDePasse);

            string empreinte = PasswordHasher.Hacher(motDePasse);

            _db.Open();
            int id;
            try
            {
                using MySqlCommand cmd = new MySqlCommand(
                    "INSERT INTO utilisateurs (nom, prenom, email, login, mot_de_passe, role, est_actif) " +
                    "VALUES (@nom, @prenom, @email, @login, @hash, @role, TRUE); SELECT LAST_INSERT_ID();",
                    _db.Connection);
                cmd.Parameters.AddWithValue("@nom", nom);
                cmd.Parameters.AddWithValue("@prenom", prenom);
                cmd.Parameters.AddWithValue("@email", email);
                cmd.Parameters.AddWithValue("@login", login);
                cmd.Parameters.AddWithValue("@hash", empreinte);
                cmd.Parameters.AddWithValue("@role", Roles.VersBase(role));
                id = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                throw new InvalidOperationException("Un compte utilise déjà ce login ou cette adresse email.", ex);
            }

            return ChargerParId(id)
                ?? throw new InvalidOperationException("Le compte a été créé mais reste introuvable en base.");
        }

        private void DefinirLectureNotification(Utilisateur acteur, int idNotification, bool lue)
        {
            VerifierAccesNotifications(acteur);

            _db.Open();
            using (MySqlCommand verifier = new MySqlCommand(
                "SELECT COUNT(*) FROM notifications WHERE id_notification = @id AND id_utilisateur = @utilisateur;",
                _db.Connection))
            {
                verifier.Parameters.AddWithValue("@id", idNotification);
                verifier.Parameters.AddWithValue("@utilisateur", acteur.Id);
                int existe = Convert.ToInt32(verifier.ExecuteScalar(), CultureInfo.InvariantCulture);
                if (existe == 0)
                {
                    throw new ArgumentException(
                        "Notification introuvable pour ce compte.", nameof(idNotification));
                }
            }

            using MySqlCommand cmd = new MySqlCommand(
                "UPDATE notifications SET est_lue = @lue WHERE id_notification = @id AND id_utilisateur = @utilisateur;",
                _db.Connection);
            cmd.Parameters.AddWithValue("@lue", lue);
            cmd.Parameters.AddWithValue("@id", idNotification);
            cmd.Parameters.AddWithValue("@utilisateur", acteur.Id);
            cmd.ExecuteNonQuery();
        }

        private int CompterAdministrateursActifs()
        {
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM utilisateurs WHERE role = 'administrateur' AND est_actif = TRUE;",
                _db.Connection);
            return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        private bool CompteExiste(int idUtilisateur)
        {
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM utilisateurs WHERE id_utilisateur = @id;", _db.Connection);
            cmd.Parameters.AddWithValue("@id", idUtilisateur);
            return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
        }

        private Utilisateur? ChargerParLogin(string login)
        {
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                string.Concat(SelectUtilisateurs, " WHERE login = @login LIMIT 1;"), _db.Connection);
            cmd.Parameters.AddWithValue("@login", login);
            using MySqlDataReader reader = cmd.ExecuteReader();
            return reader.Read() ? LireUtilisateur(reader) : null;
        }

        private async Task<Utilisateur?> ChargerParLoginAsync(string login, CancellationToken cancellationToken)
        {
            await _db.OpenAsync(cancellationToken).ConfigureAwait(false);
            using MySqlCommand cmd = new MySqlCommand(
                string.Concat(SelectUtilisateurs, " WHERE login = @login LIMIT 1;"), _db.Connection);
            cmd.Parameters.AddWithValue("@login", login);
            using MySqlDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
                ? LireUtilisateur(reader)
                : null;
        }

        private Utilisateur? ChargerParId(int idUtilisateur)
        {
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                string.Concat(SelectUtilisateurs, " WHERE id_utilisateur = @id LIMIT 1;"), _db.Connection);
            cmd.Parameters.AddWithValue("@id", idUtilisateur);
            using MySqlDataReader reader = cmd.ExecuteReader();
            return reader.Read() ? LireUtilisateur(reader) : null;
        }

        private Notification? ChargerNotification(int idNotification)
        {
            _db.Open();
            using MySqlCommand cmd = new MySqlCommand(
                string.Concat(SelectNotifications, " WHERE id_notification = @id LIMIT 1;"), _db.Connection);
            cmd.Parameters.AddWithValue("@id", idNotification);
            using MySqlDataReader reader = cmd.ExecuteReader();
            return reader.Read() ? LireNotification(reader) : null;
        }

        private static Utilisateur LireUtilisateur(MySqlDataReader reader)
        {
            RoleUtilisateur role = Roles.DepuisBase(Convert.ToString(reader["role"], CultureInfo.InvariantCulture));
            Utilisateur utilisateur = Utilisateur.CreerSelonRole(role);

            utilisateur.Id = Convert.ToInt32(reader["id_utilisateur"], CultureInfo.InvariantCulture);
            utilisateur.Nom = Convert.ToString(reader["nom"], CultureInfo.InvariantCulture) ?? string.Empty;
            utilisateur.Prenom = Convert.ToString(reader["prenom"], CultureInfo.InvariantCulture) ?? string.Empty;
            utilisateur.Email = Convert.ToString(reader["email"], CultureInfo.InvariantCulture) ?? string.Empty;
            utilisateur.Login = Convert.ToString(reader["login"], CultureInfo.InvariantCulture) ?? string.Empty;
            utilisateur.MotDePasseHash = Convert.ToString(reader["mot_de_passe"], CultureInfo.InvariantCulture) ?? string.Empty;
            utilisateur.EstActif = Convert.ToBoolean(reader["est_actif"], CultureInfo.InvariantCulture);
            utilisateur.DateCreation = Convert.ToDateTime(reader["date_creation"], CultureInfo.InvariantCulture);

            return utilisateur;
        }

        private static Notification LireNotification(MySqlDataReader reader)
        {
            return new Notification
            {
                Id = Convert.ToInt32(reader["id_notification"], CultureInfo.InvariantCulture),
                IdUtilisateur = Convert.ToInt32(reader["id_utilisateur"], CultureInfo.InvariantCulture),
                Titre = Convert.ToString(reader["titre"], CultureInfo.InvariantCulture) ?? string.Empty,
                Message = Convert.ToString(reader["message"], CultureInfo.InvariantCulture) ?? string.Empty,
                Type = TypesAlerte.DepuisBase(Convert.ToString(reader["type_alerte"], CultureInfo.InvariantCulture)),
                EstLue = Convert.ToBoolean(reader["est_lue"], CultureInfo.InvariantCulture),
                DateCreation = Convert.ToDateTime(reader["date_creation"], CultureInfo.InvariantCulture)
            };
        }

        private static void VerifierAccesNotifications(Utilisateur? acteur)
        {
            VerifierHabilitation(acteur, Habilitation.GererNotifications);
        }

        private static string Nettoyer(string? valeur)
        {
            return (valeur ?? string.Empty).Trim();
        }

        private static void ValiderIdentite(string nom, string prenom, string email, string login)
        {
            if (nom.Length == 0 || nom.Length > 100)
            {
                throw new ArgumentException("Le nom est obligatoire (100 caractères maximum).", nameof(nom));
            }

            if (prenom.Length == 0 || prenom.Length > 100)
            {
                throw new ArgumentException("Le prénom est obligatoire (100 caractères maximum).", nameof(prenom));
            }

            if (email.Length == 0 || email.Length > 150)
            {
                throw new ArgumentException("L'email est obligatoire (150 caractères maximum).", nameof(email));
            }

            try
            {
                MailAddress adresse = new MailAddress(email);
                if (!string.Equals(adresse.Address, email, StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException();
                }
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                throw new ArgumentException("L'adresse email n'est pas valide.", nameof(email));
            }

            if (login.Length < 3 || login.Length > 50)
            {
                throw new ArgumentException("Le login doit contenir entre 3 et 50 caractères.", nameof(login));
            }

            if (login.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException("Le login ne doit pas contenir d'espace.", nameof(login));
            }
        }

        private static void ValiderMotDePasse(string? motDePasse)
        {
            if (string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < 8)
            {
                throw new ArgumentException("Le mot de passe doit contenir au moins 8 caractères.", nameof(motDePasse));
            }

            if (!motDePasse.Any(char.IsLetter) || !motDePasse.Any(char.IsDigit))
            {
                throw new ArgumentException(
                    "Le mot de passe doit contenir au moins une lettre et un chiffre.", nameof(motDePasse));
            }
        }

        public void Dispose()
        {
            if (_ownsDb)
            {
                _db.Dispose();
            }
        }
    }
}
