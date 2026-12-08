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
        public int Id { get; set; }
        public string Immatriculation { get; set; } = string.Empty;
        public string Marque { get; set; } = string.Empty;
        public string Modele { get; set; } = string.Empty;
        public decimal TarifJournalier { get; set; }
        public StatutVehicule Statut { get; set; } = StatutVehicule.Disponible;

        public bool EstDisponiblePourLocation()
        {
            return Statut == StatutVehicule.Disponible && TarifJournalier > 0;
        }

        public string DescriptionComplete()
        {
            return $"{Marque} {Modele} ({Immatriculation})";
        }
    }
}