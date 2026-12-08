using System;

namespace Vroum.Classes
{
    public enum StatutVehicule
    {
        Disponible,
        Loue,
        EnMaintenance
    }

    public class Vehicule
    {
        public int Id { get; set; }                              // id_vehicule
        public string Immatriculation { get; set; } = "";        // immatriculation
        public string TypeVehicule { get; set; } = "";           // type_vehicule
        public string Marque { get; set; } = "";                 // marque
        public string Modele { get; set; } = "";                 // modele
        public int CapacitePlaces { get; set; }                  // capacite_places > 0
        public decimal PrixJournalier { get; set; }              // prix_journalier
        public bool AvecChauffeur { get; set; }                  // avec_chauffeur
        public StatutVehicule Statut { get; set; } = StatutVehicule.Disponible;

        // Conversion explicite vers l'ENUM MySQL etat.
        public static string StatutVersBase(StatutVehicule statut)
        {
            switch (statut)
            {
                case StatutVehicule.Disponible: return "disponible";
                case StatutVehicule.Loue: return "loue";
                case StatutVehicule.EnMaintenance: return "maintenance";
                default: throw new ArgumentOutOfRangeException(nameof(statut));
            }
        }

        public static StatutVehicule StatutDepuisBase(string valeur)
        {
            switch ((valeur ?? "").Trim().ToLowerInvariant())
            {
                case "disponible": return StatutVehicule.Disponible;
                case "loue": return StatutVehicule.Loue;
                case "maintenance": return StatutVehicule.EnMaintenance;
                default: throw new ArgumentException("Statut de vehicule inconnu : " + valeur, nameof(valeur));
            }
        }

        public bool EstDisponiblePourLocation()
        {
            return Statut == StatutVehicule.Disponible && PrixJournalier > 0m;
        }

        public string DescriptionComplete()
        {
            return Marque + " " + Modele + " (" + TypeVehicule + "), "
                 + CapacitePlaces + " places, "
                 + PrixJournalier.ToString("N0") + " FCFA/jour, "
                 + (AvecChauffeur ? "avec chauffeur" : "sans chauffeur")
                 + ", etat : " + StatutVersBase(Statut);
        }

        public void Valider()
        {
            if (string.IsNullOrWhiteSpace(Immatriculation))
                throw new ArgumentException("L'immatriculation est obligatoire.");
            if (string.IsNullOrWhiteSpace(TypeVehicule))
                throw new ArgumentException("Le type de vehicule est obligatoire.");
            if (CapacitePlaces <= 0)
                throw new ArgumentException("La capacite doit depasser 0 place.");
            if (PrixJournalier <= 0m)
                throw new ArgumentException("Le prix journalier doit depasser 0 FCFA.");
        }
    }
}