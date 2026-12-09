using System;

namespace Vroum.Classes
{
    /// <summary>
    /// Types d'alerte internes (valeurs de l'ENUM MySQL <c>notifications.type_alerte</c>).
    /// </summary>
    public enum TypeAlerte
    {
        Reservation = 0,
        Depart = 1,
        Location = 2,
        Systeme = 3
    }

    /// <summary>
    /// Conversion entre <see cref="TypeAlerte"/> et les valeurs stockées en base.
    /// </summary>
    public static class TypesAlerte
    {
        public const string Reservation = "reservation";
        public const string Depart = "depart";
        public const string Location = "location";
        public const string Systeme = "systeme";

        public static string VersBase(TypeAlerte type)
        {
            switch (type)
            {
                case TypeAlerte.Reservation:
                    return Reservation;
                case TypeAlerte.Depart:
                    return Depart;
                case TypeAlerte.Location:
                    return Location;
                case TypeAlerte.Systeme:
                    return Systeme;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Type d'alerte inconnu.");
            }
        }

        public static bool TryParse(string? valeur, out TypeAlerte type)
        {
            switch (valeur?.Trim().ToLowerInvariant())
            {
                case Reservation:
                    type = TypeAlerte.Reservation;
                    return true;
                case Depart:
                    type = TypeAlerte.Depart;
                    return true;
                case Location:
                    type = TypeAlerte.Location;
                    return true;
                case Systeme:
                    type = TypeAlerte.Systeme;
                    return true;
                default:
                    type = TypeAlerte.Systeme;
                    return false;
            }
        }

        public static TypeAlerte DepuisBase(string? valeur)
        {
            if (!TryParse(valeur, out TypeAlerte type))
            {
                throw new InvalidOperationException(
                    $"Type d'alerte « {valeur} » inconnu (attendu : reservation, depart, location, systeme).");
            }

            return type;
        }

        public static string Libelle(TypeAlerte type)
        {
            switch (type)
            {
                case TypeAlerte.Reservation:
                    return "Réservation";
                case TypeAlerte.Depart:
                    return "Départ";
                case TypeAlerte.Location:
                    return "Location";
                case TypeAlerte.Systeme:
                    return "Système";
                default:
                    return type.ToString();
            }
        }
    }

    /// <summary>
    /// Notification interne destinée à un membre du personnel
    /// (table <c>notifications</c>).
    /// </summary>
    public class Notification
    {
        public int Id { get; set; }

        /// <summary>Destinataire de la notification.</summary>
        public int IdUtilisateur { get; set; }

        public string Titre { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public TypeAlerte Type { get; set; } = TypeAlerte.Systeme;

        public bool EstLue { get; set; }

        public DateTime DateCreation { get; set; } = DateTime.Now;

        /// <summary>Vrai tant que la notification n'a pas été consultée.</summary>
        public bool EstNonLue
        {
            get { return !EstLue; }
        }

        public void MarquerLue()
        {
            EstLue = true;
        }

        public void MarquerNonLue()
        {
            EstLue = false;
        }

        public override string ToString()
        {
            return string.Concat(EstLue ? "[lue] " : "[non lue] ", Titre);
        }
    }
}
