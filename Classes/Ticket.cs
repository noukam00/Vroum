using System;

namespace Vroum.Classes
{
    public class Ticket
    {
        public string NumeroTicket { get; set; } = string.Empty;
        public string PassagerNom { get; set; } = string.Empty;
        public string Depart { get; set; } = string.Empty;
        public string Destination { get; set; } = string.Empty;
        public DateTime DateDepart { get; set; }
        public string Siege { get; set; } = string.Empty;
        public bool Confirme { get; set; }
        // Souche detachee automatiquement a la confirmation
        public bool SoucheDetachee { get; set; }
        public string PayloadQr { get; set; } = string.Empty;
    }
}