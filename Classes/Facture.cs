using System;

namespace Vroum.Classes
{
    public class Facture
    {
        public string NumeroFacture { get; set; } = string.Empty;
        public int LocationId { get; set; }
        public DateTime DateEmission { get; set; } = DateTime.Now;
        public string ClientNom { get; set; } = string.Empty;
        public string VehiculeInfos { get; set; } = string.Empty;
        public string ChauffeurNom { get; set; } = "Sans chauffeur";
        public string ChauffeurTelephone { get; set; } = "-";
        public decimal SousTotal { get; set; }
        public decimal Caution { get; set; }
        public decimal TotalPaye { get; set; }
        public string CodeQr { get; set; } = string.Empty;
    }
}