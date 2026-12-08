using System.Collections.Generic;
using System.Linq;
using Vroum.Classes;

namespace Vroum.Data.Repositories
{
    public class VehiculeRepository
    {
        private readonly List<Vehicule> _vehicules = new List<Vehicule>();
        private readonly List<Location> _locations = new List<Location>();
        private readonly List<Paiement> _paiements = new List<Paiement>();
        private readonly List<Facture> _factures = new List<Facture>();

        public void AjouterVehicule(Vehicule vehicule) => _vehicules.Add(vehicule);

        public Vehicule? GetVehiculeById(int id) =>
            _vehicules.FirstOrDefault(v => v.Id == id);

        public List<Vehicule> GetTousVehicules() => _vehicules.ToList();

        public List<Vehicule> GetVehiculesDisponibles() =>
            _vehicules.Where(v => v.Statut == StatutVehicule.Disponible).ToList();

        public void MettreEnMaintenance(int vehiculeId)
        {
            var v = GetVehiculeById(vehiculeId);
            if (v != null)
                v.Statut = StatutVehicule.EnMaintenance;
        }

        public void AjouterLocation(Location location) => _locations.Add(location);

        public Location? GetLocationById(int id) =>
            _locations.FirstOrDefault(l => l.Id == id);

        public List<Location> GetLocationsParVehicule(int vehiculeId) =>
            _locations.Where(l => l.VehiculeId == vehiculeId).ToList();

        public void AjouterPaiement(Paiement paiement) => _paiements.Add(paiement);

        public Paiement? GetPaiementParLocation(int locationId) =>
            _paiements.FirstOrDefault(p => p.LocationId == locationId);

        public void AjouterFacture(Facture facture) => _factures.Add(facture);

        public List<Facture> GetToutesFactures() => _factures.ToList();
    }
}