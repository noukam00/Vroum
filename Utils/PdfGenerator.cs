using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Vroum.Classes;

namespace Vroum.Utils
{
    public class PdfGenerator
    {
        public string GenererTicketEmbarquement(Ticket ticket, string dossierSortie)
        {
            Directory.CreateDirectory(dossierSortie);
            if (ticket.Confirme)
                ticket.SoucheDetachee = true;

            string chemin = Path.Combine(dossierSortie, $"Ticket_{ticket.NumeroTicket}.pdf");
            var sb = new StringBuilder();
            sb.AppendLine("%PDF-1.4");
            sb.AppendLine("%% Format: Carte d'embarquement 210mm x 99mm");
            sb.AppendLine($"VROUM - TICKET EMBARQUEMENT ({ticket.NumeroTicket})");
            sb.AppendLine($"Passager: {ticket.PassagerNom} | Siege: {ticket.Siege}");
            sb.AppendLine($"Trajet: {ticket.Depart} -> {ticket.Destination} ({ticket.DateDepart:dd/MM/yyyy HH:mm})");
            sb.AppendLine($"Code QR: {ticket.PayloadQr}");
            sb.AppendLine("================ DECOUPE SOUCHE ================");
            sb.AppendLine($"SOUCHE N° {ticket.NumeroTicket} | {ticket.PassagerNom}");
            sb.AppendLine(ticket.SoucheDetachee
                ? "Etat: [SOUCHE DETACHEE - RESERVATION CONFIRMEE]"
                : "Etat: [EN ATTENTE DE CONFIRMATION]");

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
            sb.AppendLine($"Date d'emission: {facture.DateEmission:dd/MM/yyyy HH:mm}");
            sb.AppendLine($"Client: {facture.ClientNom}");
            sb.AppendLine($"Vehicule: {facture.VehiculeInfos}");
            sb.AppendLine($"Chauffeur affecte: {facture.ChauffeurNom} | Telephone: {facture.ChauffeurTelephone}");
            sb.AppendLine($"Sous-total: {facture.SousTotal} FCFA | Caution: {facture.Caution} FCFA | Total paye: {facture.TotalPaye} FCFA");
            sb.AppendLine($"Signature QR: {facture.CodeQr}");

            File.WriteAllText(chemin, sb.ToString());
            return chemin;
        }

        public string GenererListeVoyageurs(string titreVoyage, IEnumerable<Ticket> voyageurs, string dossierSortie)
        {
            Directory.CreateDirectory(dossierSortie);
            var liste = voyageurs.ToList();
            string chemin = Path.Combine(dossierSortie, $"Liste_Voyageurs_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
            var sb = new StringBuilder();
            sb.AppendLine("%PDF-1.4");
            sb.AppendLine($"LISTE DES VOYAGEURS - {titreVoyage} (Total: {liste.Count})");

            int index = 1;
            foreach (var v in liste)
            {
                sb.AppendLine($"{index}. {v.PassagerNom} | Siege {v.Siege} | Ticket {v.NumeroTicket}");
                index++;
            }

            File.WriteAllText(chemin, sb.ToString());
            return chemin;
        }
    }
}