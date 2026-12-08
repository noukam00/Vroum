using System;
using System.Collections.ObjectModel;
using Vroum.Business.Services;
using Vroum.Classes;

namespace Vroum.ViewModels
{
    public class PaiementsViewModel
    {
        private readonly PaiementService _paiementService;

        public ObservableCollection<Paiement> Paiements { get; } = new ObservableCollection<Paiement>();
        public string StatutMessage { get; set; } = string.Empty;

        public PaiementsViewModel(PaiementService paiementService)
        {
            _paiementService = paiementService;
        }

        public void Payer(int locationId, decimal montant)
        {
            var p = _paiementService.EnregistrerPaiement(locationId, montant);
            Paiements.Add(p);
            StatutMessage = $"Paiement {p.Reference} enregistre.";
        }

        public void AnnulerAvecRemboursement(Location location)
        {
            decimal rembourse = _paiementService.TraiterAnnulation(location, DateTime.Now);
            StatutMessage = rembourse > 0
                ? $"Remboursement effectue : {rembourse}"
                : "Aucun remboursement applicable.";
        }
    }
}