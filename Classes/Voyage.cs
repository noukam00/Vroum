using System;

namespace Vroum.Classes
{
    public class Voyage
    {
        public int Id { get; set; }
        public string Libelle { get; set; } = string.Empty;
        public DateTime DateVoyage { get; set; }
        public decimal PrixBillet { get; set; }
    }
}