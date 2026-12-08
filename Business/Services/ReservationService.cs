using System;
using Vroum.Classes;

namespace Vroum.Business.Services
{
    public class ReservationService
    {
        public Ticket CreerTicketConfirme(string numeroTicket, string passager, string depart, string destination, DateTime dateDepart, string siege)
        {
            return new Ticket
            {
                NumeroTicket = numeroTicket,
                PassagerNom = passager,
                Depart = depart,
                Destination = destination,
                DateDepart = dateDepart,
                Siege = siege,
                Confirme = true,
                SoucheDetachee = true
            };
        }
    }
}