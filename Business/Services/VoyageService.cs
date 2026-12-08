using System;
using System.Collections.Generic;
using Vroum.Classes;

namespace Vroum.Business.Services
{
    public class VoyageService
    {
        private readonly List<Ticket> _passagers = new List<Ticket>();

        public void AjouterPassager(Ticket ticket)
        {
            if (ticket != null)
                _passagers.Add(ticket);
        }

        public int NombrePassagers() => _passagers.Count;

        public List<Ticket> ListerPassagers() => new List<Ticket>(_passagers);
    }
}