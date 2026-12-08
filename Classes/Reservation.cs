using System;

namespace Vroum.Classes
{
    public class Reservation
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public int VoyageId { get; set; }
        public string Siege { get; set; } = string.Empty;
        public DateTime DateReservation { get; set; } = DateTime.Now;
        public bool EstConfirmee { get; set; }
    }
}