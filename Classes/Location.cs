using System;

namespace Vroum.Classes
{
    public enum StatutLocation
    {
        EnCours,
        Cloturee,
        Annulee
    }

    public class Location
    {
        public int Id { get; set; }
        public int VehiculeId { get; set; }
        public string ClientNom { get; set; } = string.Empty;
        public DateTime DateDebut { get; set; }
        public DateTime DateFin { get; set; }
        public DateTime DateLimiteAnnulation { get; set; }
        public decimal Caution { get; set; }
        public bool CautionRestituee { get; set; }
        public bool AvecChauffeur { get; set; }
        public string NomChauffeur { get; set; } = string.Empty;
        public string TelephoneChauffeur { get; set; } = string.Empty;
        public decimal MontantTotal { get; set; }
        public StatutLocation Statut { get; set; } = StatutLocation.EnCours;

        public int NombreJours()
        {
            var jours = (DateFin.Date - DateDebut.Date).Days;
            return jours < 1 ? 1 : jours;
        }

        public bool DatesValides()
        {
            return DateFin > DateDebut;
        }
    }
}