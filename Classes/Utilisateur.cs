using System;

namespace Vroum.Classes
{
    /// <summary>
    /// Rôles du personnel interne (valeurs de l'ENUM MySQL <c>utilisateurs.role</c>).
    /// </summary>
    public enum RoleUtilisateur
    {
        Agent = 0,
        Comptable = 1,
        Administrateur = 2
    }

    /// <summary>
    /// Conversion entre l'énumération <see cref="RoleUtilisateur"/> et les valeurs
    /// stockées en base (<c>agent</c>, <c>comptable</c>, <c>administrateur</c>).
    /// </summary>
    public static class Roles
    {
        public const string Agent = "agent";
        public const string Comptable = "comptable";
        public const string Administrateur = "administrateur";

        /// <summary>Valeur ENUM attendue par MySQL pour un rôle.</summary>
        public static string VersBase(RoleUtilisateur role)
        {
            switch (role)
            {
                case RoleUtilisateur.Agent:
                    return Agent;
                case RoleUtilisateur.Comptable:
                    return Comptable;
                case RoleUtilisateur.Administrateur:
                    return Administrateur;
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, "Rôle inconnu.");
            }
        }

        /// <summary>Lit une valeur ENUM MySQL (insensible à la casse).</summary>
        public static bool TryParse(string? valeur, out RoleUtilisateur role)
        {
            switch (valeur?.Trim().ToLowerInvariant())
            {
                case Agent:
                    role = RoleUtilisateur.Agent;
                    return true;
                case Comptable:
                    role = RoleUtilisateur.Comptable;
                    return true;
                case Administrateur:
                    role = RoleUtilisateur.Administrateur;
                    return true;
                default:
                    role = RoleUtilisateur.Agent;
                    return false;
            }
        }

        /// <summary>Comme <see cref="TryParse"/>, mais lève une exception si la valeur est invalide.</summary>
        public static RoleUtilisateur DepuisBase(string? valeur)
        {
            if (!TryParse(valeur, out RoleUtilisateur role))
            {
                throw new InvalidOperationException(
                    $"Rôle « {valeur} » inconnu dans la table utilisateurs (attendu : agent, comptable, administrateur).");
            }

            return role;
        }

        /// <summary>Libellé affichable d'un rôle.</summary>
        public static string Libelle(RoleUtilisateur role)
        {
            switch (role)
            {
                case RoleUtilisateur.Agent:
                    return "Agent";
                case RoleUtilisateur.Comptable:
                    return "Comptable";
                case RoleUtilisateur.Administrateur:
                    return "Administrateur";
                default:
                    return role.ToString();
            }
        }
    }

    /// <summary>
    /// Actions sensibles protégées par un contrôle d'habilitation dans la couche métier.
    /// Les valeurs sont des indicateurs binaires, combinables par <c>|</c>.
    /// </summary>
    [Flags]
    public enum Habilitation
    {
        Aucune = 0,

        GererVoyages = 1 << 0,
        GererDeparts = 1 << 1,
        GererReservations = 1 << 2,
        GererClients = 1 << 3,
        GererLocations = 1 << 4,
        GererFlotte = 1 << 5,
        ConsulterCarte = 1 << 6,

        GererPaiements = 1 << 7,
        GererFactures = 1 << 8,
        GererRemboursements = 1 << 9,
        ConsulterStatistiques = 1 << 10,

        GererComptes = 1 << 11,
        GererNotifications = 1 << 12,

        /// <summary>Ensemble de toutes les habilitations (administrateur).</summary>
        Toutes = GererVoyages | GererDeparts | GererReservations | GererClients |
                 GererLocations | GererFlotte | ConsulterCarte |
                 GererPaiements | GererFactures | GererRemboursements | ConsulterStatistiques |
                 GererComptes | GererNotifications
    }

    /// <summary>
    /// Compte du personnel de l'agence (table <c>utilisateurs</c>).
    /// La classe mère ne possède aucune habilitation : les droits sont portés par les
    /// classes filles <see cref="Agent"/>, <see cref="Comptable"/> et
    /// <see cref="Administrateur"/>, ce qui garantit un refus par défaut.
    /// Utiliser <see cref="CreerSelonRole"/> pour instancier le bon type.
    /// </summary>
    public class Utilisateur
    {
        public int Id { get; set; }

        public string Nom { get; set; } = string.Empty;

        public string Prenom { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Login { get; set; } = string.Empty;

        /// <summary>
        /// Empreinte PBKDF2 du mot de passe (voir <c>AuthService.HacherMotDePasse</c>).
        /// Le mot de passe en clair n'est jamais conservé.
        /// </summary>
        public string MotDePasseHash { get; set; } = string.Empty;

        public RoleUtilisateur Role { get; set; } = RoleUtilisateur.Agent;

        public bool EstActif { get; set; } = true;

        public DateTime DateCreation { get; set; } = DateTime.Now;

        /// <summary>Prénom et nom concaténés, pour l'affichage.</summary>
        public string NomComplet
        {
            get
            {
                string complet = string.Concat(Prenom, " ", Nom).Trim();
                return complet.Length == 0 ? Login : complet;
            }
        }

        /// <summary>
        /// Habilitations accordées à ce type de compte. Vide par défaut (refus par défaut),
        /// surchargé par chaque classe fille.
        /// </summary>
        public virtual Habilitation Habilitations
        {
            get { return Habilitation.Aucune; }
        }

        /// <summary>Vrai si le compte possède l'habilitation demandée (toutes les valeurs combinées).</summary>
        public bool Possede(Habilitation habilitation)
        {
            return habilitation == Habilitation.Aucune
                || (Habilitations & habilitation) == habilitation;
        }

        /// <summary>Crée l'instance concrète correspondant à un rôle lu en base.</summary>
        public static Utilisateur CreerSelonRole(RoleUtilisateur role)
        {
            switch (role)
            {
                case RoleUtilisateur.Agent:
                    return new Agent();
                case RoleUtilisateur.Comptable:
                    return new Comptable();
                case RoleUtilisateur.Administrateur:
                    return new Administrateur();
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, "Rôle inconnu.");
            }
        }

        /// <summary>Ne jamais exposer l'empreinte du mot de passe dans un journal ou une vue.</summary>
        public override string ToString()
        {
            return string.Concat(NomComplet, " (", Roles.Libelle(Role), ")");
        }
    }

    /// <summary>
    /// Agent d'agence : voyages, départs, réservations, clients, locations, carte et GPS.
    /// </summary>
    public class Agent : Utilisateur
    {
        public Agent()
        {
            Role = RoleUtilisateur.Agent;
        }

        public override Habilitation Habilitations
        {
            get
            {
                return Habilitation.GererVoyages
                     | Habilitation.GererDeparts
                     | Habilitation.GererReservations
                     | Habilitation.GererClients
                     | Habilitation.GererLocations
                     | Habilitation.ConsulterCarte
                     | Habilitation.GererNotifications;
            }
        }
    }

    /// <summary>
    /// Comptable : paiements, factures, remboursements et tableau de bord financier.
    /// </summary>
    public class Comptable : Utilisateur
    {
        public Comptable()
        {
            Role = RoleUtilisateur.Comptable;
        }

        public override Habilitation Habilitations
        {
            get
            {
                return Habilitation.GererPaiements
                     | Habilitation.GererFactures
                     | Habilitation.GererRemboursements
                     | Habilitation.ConsulterStatistiques
                     | Habilitation.GererNotifications;
            }
        }
    }

    /// <summary>
    /// Administrateur : accès total, y compris la gestion des comptes utilisateurs.
    /// </summary>
    public class Administrateur : Utilisateur
    {
        public Administrateur()
        {
            Role = RoleUtilisateur.Administrateur;
        }

        public override Habilitation Habilitations
        {
            get { return Habilitation.Toutes; }
        }
    }
}
