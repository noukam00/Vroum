using System;

namespace Vroum.Classes
{
    public enum StatutPaiement
    {
        Paye,
        Rembourse
    }

    public class Paiement
    {
        public int Id { get; set; }
        public string Reference { get; set; } = string.Empty;
        public int LocationId { get; set; }
        public decimal Montant { get; set; }
        public decimal MontantRembourse { get; set; }
        public DateTime DatePaiement { get; set; } = DateTime.Now;
        public StatutPaiement Statut { get; set; } = StatutPaiement.Paye;
        public string MotifRemboursement { get; set; } = string.Empty;
    }
}