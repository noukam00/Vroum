using System;

namespace Vroum.Business.Services
{
    public class MapTrackingService
    {
        public string FormaterPosition(int vehiculeId, double latitude, double longitude)
        {
            return $"Vehicule #{vehiculeId} : [{latitude:F4}, {longitude:F4}] ({DateTime.Now:HH:mm})";
        }
    }
}