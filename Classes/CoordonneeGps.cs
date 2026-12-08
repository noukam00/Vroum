using System;

namespace Vroum.Classes
{
    public class CoordonneeGps
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime Horodatage { get; set; } = DateTime.Now;
    }
}