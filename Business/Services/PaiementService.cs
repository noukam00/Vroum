using System;
using Vroum.Classes;
using Vroum.Data.Repositories;

namespace Vroum.Business.Services
{
    public class PaiementService
    {
        private readonly VehiculeRepository _repo;

        public PaiementService(VehiculeRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Paiement EnregistrerPaiement(int locationId, decimal montant)
        {
            if (montant <= 0)
                throw new ArgumentException("Le montant du paiement doit etre superieur a zero.");

            var paiement = new Paiement
            {
                Id = new Random().Next(100, 999),
                Reference = "PAY-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(),
                LocationId = locationId,
                Montant = montant,
                DatePaiement = DateTime.Now,
                Statut = StatutPaiement.Paye
            };

            _repo.AjouterPaiement(paiement);
            return paiement;
        }

        public decimal TraiterAnnulation(Location location, DateTime dateAnnulation)
        {
            var paiement = _repo.GetPaiementParLocation(location.Id);
            if (paiement == null || paiement.Statut == StatutPaiement.Rembourse)
                return 0m;

            if (dateAnnulation <= location.DateLimiteAnnulation)
            {
                paiement.MontantRembourse = paiement.Montant;
                paiement.Statut = StatutPaiement.Rembourse;
                paiement.MotifRemboursement = "Annulation avant date limite";
                location.Statut = StatutLocation.Annulee;
                return paiement.MontantRembourse;
            }

            return 0m;
        }

        public decimal RembourserSurplus(Paiement paiement, decimal nouveauMontantDu)
        {
            if (paiement == null)
                throw new ArgumentNullException(nameof(paiement));

            if (paiement.Montant > nouveauMontantDu && nouveauMontantDu >= 0)
            {
                decimal surplus = paiement.Montant - nouveauMontantDu;
                paiement.MontantRembourse += surplus;
                paiement.Statut = StatutPaiement.Rembourse;
                paiement.MotifRemboursement = "Remboursement de surplus";
                return surplus;
            }

            return 0m;
        }
    }
}