using System;

namespace Vroum.Classes
{
    public class Depart
    {
        public int Id { get; set; }
        public string VilleDepart { get; set; } = string.Empty;
        public string VilleArrivee { get; set; } = string.Empty;
        public DateTime HeureDepart { get; set; }
    }
}