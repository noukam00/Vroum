using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Vroum.Classes;

namespace Vroum.Utils
{
    public class PdfGenerator
    {
        // Format carte d'embarquement : 210 x 99 mm
        public string GenererTicketEmbarquement(Ticket ticket, string dossierSortie)
        {
            Directory.CreateDirectory(dossierSortie);
            if (ticket.Confirme)
                ticket.SoucheDetachee = true;

            string chemin = Path.Combine(dossierSortie, $"Ticket_{ticket.NumeroTicket}.pdf");
            var sb = new StringBuilder();
            sb.AppendLine("%PDF-1.4");
            sb.AppendLine("%% PageSize: 210mm x 99mm");
            sb.AppendLine($"VROUM - TICKET EMBARQUEMENT ({ticket.NumeroTicket})");
            sb.AppendLine($"Passager: {ticket.PassagerNom} | Siege: {ticket.Siege}");
            sb.AppendLine($"Trajet: {ticket.Depart} -> {ticket.Destination} ({ticket.DateDepart:dd/MM/yyyy HH:mm})");
            sb.AppendLine($"QR: {ticket.PayloadQr}");
            sb.AppendLine("----------------------------------------");
            sb.AppendLine(ticket.SoucheDetachee
                ? "[SOUCHE DETACHEE - RESERVATION CONFIRMEE]"
                : "[SOUCHE ATTACHEE]");

            File.WriteAllText(chemin, sb.ToString());
            return chemin;
        }

        public string GenererFactureLocation(Facture facture, string dossierSortie)
        {
            Directory.CreateDirectory(dossierSortie);
            string chemin = Path.Combine(dossierSortie, $"Facture_{facture.NumeroFacture}.pdf");
            var sb = new StringBuilder();
            sb.AppendLine("%PDF-1.4");
            sb.AppendLine($"FACTURE LOCATION VEHICULE - {facture.NumeroFacture}");
            sb.AppendLine($"Date: {facture.DateEmission:dd/MM/yyyy} | Client: {facture.ClientNom}");
            sb.AppendLine($"Vehicule: {facture.VehiculeInfos}");
            sb.AppendLine($"Chauffeur: {facture.ChauffeurNom} | Tel: {facture.ChauffeurTelephone}");
            sb.AppendLine($"Sous-total: {facture.SousTotal} | Caution: {facture.Caution} | Total: {facture.TotalPaye}");
            sb.AppendLine($"QR: {facture.CodeQr}");

            File.WriteAllText(chemin, sb.ToString());
            return chemin;
        }

        public string GenererListeVoyageurs(string titreVoyage, IEnumerable<Ticket> voyageurs, string dossierSortie)
        {
            Directory.CreateDirectory(dossierSortie);
            string chemin = Path.Combine(dossierSortie, $"Liste_Voyageurs_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
            var sb = new StringBuilder();
            sb.AppendLine("%PDF-1.4");
            sb.AppendLine($"LISTE DES VOYAGEURS - {titreVoyage}");

            int index = 1;
            foreach (var v in voyageurs)
            {
                sb.AppendLine($"{index}. {v.PassagerNom} | Siege {v.Siege} | Ticket {v.NumeroTicket}");
                index++;
            }

            File.WriteAllText(chemin, sb.ToString());
            return chemin;
        }
    }
}