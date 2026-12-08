using System;
using System.Linq;
using Vroum.Classes;
using Vroum.Data.Repositories;

namespace Vroum.Business.Services
{
    public class LocationService
    {
        private readonly VehiculeRepository _repo;
        private const decimal TarifJournalierChauffeur = 15000m;

        public LocationService(VehiculeRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public bool EstDisponible(int vehiculeId, DateTime debut, DateTime fin)
        {
            if (fin <= debut)
                return false;

            var vehicule = _repo.GetVehiculeById(vehiculeId);
            if (vehicule == null || vehicule.Statut == StatutVehicule.EnMaintenance)
                return false;

            var locations = _repo.GetLocationsParVehicule(vehiculeId)
                .Where(l => l.Statut != StatutLocation.Annulee);

            foreach (var loc in locations)
            {
                bool chevauche = debut < loc.DateFin && fin > loc.DateDebut;
                if (chevauche)
                    return false;
            }

            return true;
        }

        public decimal CalculerTarif(Vehicule vehicule, DateTime debut, DateTime fin, bool avecChauffeur)
        {
            int jours = (fin.Date - debut.Date).Days;
            if (jours < 1) jours = 1;

            decimal total = jours * vehicule.TarifJournalier;
            if (avecChauffeur)
                total += jours * TarifJournalierChauffeur;

            return total;
        }

        public Location CreerLocation(
            int vehiculeId,
            string clientNom,
            DateTime debut,
            DateTime fin,
            DateTime dateLimiteAnnulation,
            decimal caution,
            bool avecChauffeur,
            string nomChauffeur = "",
            string telChauffeur = "")
        {
            if (string.IsNullOrWhiteSpace(clientNom))
                throw new ArgumentException("Le nom du client est obligatoire.");

            if (avecChauffeur && string.IsNullOrWhiteSpace(nomChauffeur))
                throw new ArgumentException("Le nom du chauffeur doit etre renseigne.");

            if (!EstDisponible(vehiculeId, debut, fin))
                throw new InvalidOperationException("Vehicule indisponible sur cette periode ou en maintenance.");

            var vehicule = _repo.GetVehiculeById(vehiculeId)!;
            var location = new Location
            {
                Id = new Random().Next(1000, 9999),
                VehiculeId = vehiculeId,
                ClientNom = clientNom,
                DateDebut = debut,
                DateFin = fin,
                DateLimiteAnnulation = dateLimiteAnnulation,
                Caution = caution,
                CautionRestituee = false,
                AvecChauffeur = avecChauffeur,
                NomChauffeur = avecChauffeur ? nomChauffeur : string.Empty,
                TelephoneChauffeur = avecChauffeur ? telChauffeur : string.Empty,
                MontantTotal = CalculerTarif(vehicule, debut, fin, avecChauffeur),
                Statut = StatutLocation.EnCours
            };

            vehicule.Statut = StatutVehicule.Loue;
            _repo.AjouterLocation(location);
            return location;
        }

        public void CloturerLocation(int locationId, bool restituerCaution = true)
        {
            var location = _repo.GetLocationById(locationId)
                ?? throw new InvalidOperationException("Location introuvable.");

            var vehicule = _repo.GetVehiculeById(location.VehiculeId);
            if (vehicule != null)
                vehicule.Statut = StatutVehicule.Disponible;

            location.CautionRestituee = restituerCaution;
            location.Statut = StatutLocation.Cloturee;
        }
    }
}