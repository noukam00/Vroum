using System;
using System.Collections.ObjectModel;
using Vroum.Business.Services;
using Vroum.Classes;

namespace Vroum.ViewModels
{
    public class LocationsViewModel
    {
        private readonly LocationService _locationService;

        public ObservableCollection<Location> Locations { get; } = new ObservableCollection<Location>();
        public string MessageEtat { get; set; } = string.Empty;

        public LocationsViewModel(LocationService locationService)
        {
            _locationService = locationService;
        }

        public void LouerVehicule(int vehiculeId, string client, DateTime debut, DateTime fin, decimal caution, bool avecChauffeur, string chauffeur, string tel)
        {
            var loc = _locationService.CreerLocation(vehiculeId, client, debut, fin, debut.AddDays(-1), caution, avecChauffeur, chauffeur, tel);
            Locations.Add(loc);
            MessageEtat = $"Location #{loc.Id} creee ({loc.MontantTotal}).";
        }

        public void Cloturer(int locationId, bool restituerCaution)
        {
            _locationService.CloturerLocation(locationId, restituerCaution);
            MessageEtat = $"Location #{locationId} cloturee.";
        }
    }
}