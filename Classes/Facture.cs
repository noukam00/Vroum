using System;

namespace Vroum.Classes
{
    public class Facture
    {
        public int IdFacture { get; set; }                       // id_facture
        public string NumeroFacture { get; set; } = "";          // numero_facture UNIQUE
        public int IdPaiement { get; set; }                      // id_paiement NOT NULL UNIQUE
        public int? IdLocation { get; set; }                     // id_location NULL
        public int? IdReservation { get; set; }                  // id_reservation NULL
        public decimal MontantHt { get; set; }                   // montant_ht
        public decimal MontantTtc { get; set; }                  // montant_ttc >= montant_ht
        public string CodeQrData { get; set; } = "";             // code_qr_data TEXT NOT NULL
        public DateTime DateEmission { get; set; } = DateTime.Now;

        // NON PERSISTE : donnees d'affichage, remplies par jointure au moment de l'edition.
        public string ClientNom { get; set; } = "";
        public string VehiculeInfos { get; set; } = "";
        public string ChauffeurNom { get; set; } = "";
        public string ChauffeurTelephone { get; set; } = "";
        public decimal Caution { get; set; }
        public decimal TotalPaye { get; set; }

        public void Valider()
        {
            if (string.IsNullOrWhiteSpace(NumeroFacture))
                throw new ArgumentException("Le numero de facture est obligatoire.");
            if (IdPaiement <= 0)
                throw new ArgumentException("Une facture doit etre liee a un paiement.");
            if (MontantHt < 0m)
                throw new ArgumentException("Le montant HT ne peut pas etre negatif.");
            if (MontantTtc < MontantHt)
                throw new ArgumentException("Le montant TTC doit etre superieur ou egal au montant HT.");
            if (string.IsNullOrWhiteSpace(CodeQrData))
                throw new ArgumentException("Le code QR est obligatoire.");
        }
    }
}