using System;

namespace Vroum.Classes
{
    public enum StatutLocation
    {
        Demandee,
        Validee,
        EnCours,
        Terminee,
        Annulee
    }

    public class Location
    {
        public int Id { get; set; }                              // id_location
        public string ReferenceLoc { get; set; } = "";           // reference_loc UNIQUE
        public int IdClient { get; set; }                        // id_client (FK clients)
        public int IdVehicule { get; set; }                      // id_vehicule (FK vehicules)
        public int? IdChauffeur { get; set; }                    // id_chauffeur NULL si sans chauffeur
        public int IdUtilisateur { get; set; }                   // id_utilisateur NOT NULL (audit)
        public DateTime DateDebut { get; set; }                  // date_debut
        public DateTime DateFinPrevue { get; set; }              // date_fin_prevue
        public DateTime? DateRetourReelle { get; set; }          // date_retour_reelle
        public decimal MontantTotal { get; set; }                // montant_total
        public decimal MontantCaution { get; set; }              // montant_caution
        public bool CautionRestituee { get; set; }               // caution_restituee
        public StatutLocation Statut { get; set; } = StatutLocation.Demandee;

        // Regle metier, pas une colonne : 24 h avant le debut.
        public const int DelaiAnnulationHeures = 24;

        public DateTime DateLimiteAnnulation
        {
            get { return DateDebut.AddHours(-DelaiAnnulationHeures); }
        }

        // Meme regle que la contrainte SQL : date_fin_prevue > date_debut.
        public bool DatesValides()
        {
            return DateFinPrevue > DateDebut;
        }

        public bool EstActive()
        {
            return Statut == StatutLocation.Demandee
                || Statut == StatutLocation.Validee
                || Statut == StatutLocation.EnCours;
        }

        public int NombreDeJours()
        {
            int jours = (DateFinPrevue.Date - DateDebut.Date).Days;
            return jours < 1 ? 1 : jours;
        }

        public static string StatutVersBase(StatutLocation statut)
        {
            switch (statut)
            {
                case StatutLocation.Demandee: return "demandee";
                case StatutLocation.Validee: return "validee";
                case StatutLocation.EnCours: return "en_cours";
                case StatutLocation.Terminee: return "terminee";
                case StatutLocation.Annulee: return "annulee";
                default: throw new ArgumentOutOfRangeException(nameof(statut));
            }
        }

        public static StatutLocation StatutDepuisBase(string valeur)
        {
            switch ((valeur ?? "").Trim().ToLowerInvariant())
            {
                case "demandee": return StatutLocation.Demandee;
                case "validee": return StatutLocation.Validee;
                case "en_cours": return StatutLocation.EnCours;
                case "terminee": return StatutLocation.Terminee;
                case "annulee": return StatutLocation.Annulee;
                default: throw new ArgumentException("Statut de location inconnu : " + valeur, nameof(valeur));
            }
        }
    }
}