using System.Collections.Generic;

namespace Vroum.Classes
{
    public class TrajetTrace
    {
        public int VehiculeId { get; set; }
        public List<CoordonneeGps> Points { get; set; } = new List<CoordonneeGps>();
    }
}