using System;

namespace Vroum.Classes
{
    public enum ModeDePaiement
    {
        Especes,
        CarteSimulee,
        Virement,
        MobileMoney
    }

    public enum TypeOperationPaiement
    {
        Encaissement,
        RemboursementTotal,
        RemboursementSurplus
    }

    public enum StatutPaiement
    {
        Paye,
        Rembourse
    }

    public class Paiement
    {
        public int Id { get; set; }                              // id_paiement
        public string ReferencePaie { get; set; } = "";          // reference_paie UNIQUE
        public int? IdReservation { get; set; }                  // id_reservation (exclusif)
        public int? IdLocation { get; set; }                     // id_location (exclusif)
        public int IdUtilisateur { get; set; }                   // id_utilisateur NOT NULL
        public decimal Montant { get; set; }                     // montant
        public ModeDePaiement ModePaiement { get; set; } = ModeDePaiement.Especes;
        public TypeOperationPaiement TypeOperation { get; set; } = TypeOperationPaiement.Encaissement;
        public StatutPaiement Statut { get; set; } = StatutPaiement.Paye;
        public DateTime DatePaiement { get; set; } = DateTime.Now;
        public string MotifRemboursement { get; set; } = null;

        // NON PERSISTE : resume calcule (somme des remboursements de la location).
        public decimal MontantRembourse { get; set; }

        public bool EstRemboursement()
        {
            return TypeOperation != TypeOperationPaiement.Encaissement;
        }

        // Regle des CHECK SQL, validee avant l'INSERT pour un message clair.
        public void Valider()
        {
            if (Montant <= 0m)
                throw new ArgumentException("Le montant doit depasser 0 FCFA.");

            if (IdReservation.HasValue == IdLocation.HasValue)
                throw new ArgumentException("Un paiement vise soit une location, soit une reservation, jamais les deux ni aucun.");

            if (IdUtilisateur <= 0)
                throw new ArgumentException("Le paiement doit indiquer l'utilisateur qui l'a enregistre.");

            if (string.IsNullOrWhiteSpace(ReferencePaie))
                throw new ArgumentException("La reference de paiement est obligatoire.");

            if (EstRemboursement() && string.IsNullOrWhiteSpace(MotifRemboursement))
                throw new ArgumentException("Le motif est obligatoire pour un remboursement.");
        }

        public static string ModeVersBase(ModeDePaiement mode)
        {
            switch (mode)
            {
                case ModeDePaiement.Especes: return "especes";
                case ModeDePaiement.CarteSimulee: return "carte_simulee";
                case ModeDePaiement.Virement: return "virement";
                case ModeDePaiement.MobileMoney: return "mobile_money";
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public static ModeDePaiement ModeDepuisBase(string valeur)
        {
            switch ((valeur ?? "").Trim().ToLowerInvariant())
            {
                case "especes": return ModeDePaiement.Especes;
                case "carte_simulee": return ModeDePaiement.CarteSimulee;
                case "virement": return ModeDePaiement.Virement;
                case "mobile_money": return ModeDePaiement.MobileMoney;
                default: throw new ArgumentException("Mode de paiement inconnu : " + valeur, nameof(valeur));
            }
        }

        public static string TypeVersBase(TypeOperationPaiement type)
        {
            switch (type)
            {
                case TypeOperationPaiement.Encaissement: return "encaissement";
                case TypeOperationPaiement.RemboursementTotal: return "remboursement_total";
                case TypeOperationPaiement.RemboursementSurplus: return "remboursement_surplus";
                default: throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        public static string StatutVersBase(StatutPaiement statut)
        {
            switch (statut)
            {
                case StatutPaiement.Paye: return "paye";
                case StatutPaiement.Rembourse: return "rembourse";
                default: throw new ArgumentOutOfRangeException(nameof(statut));
            }
        }
    }
}