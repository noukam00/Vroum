# Vroum — Pôle Flotte Automobile, Finance, PDF & QR Code

Contribution de Ndam (`ndamsahmariatou@gmail.com`) sur la branche `Ndam-flotte-PDF`.

## Périmètre réalisé
- **Flotte & Locations (`Classes/`, `VehiculeRepository`, `LocationService`)** : gestion des états (`Disponible`, `Loue`, `EnMaintenance`), contrôle des chevauchements de dates, validation des champs obligatoires, calcul du tarif selon la durée et option chauffeur, caution et clôture avec restitution.
- **Finance & Remboursements (`Paiement`, `PaiementService`)** : suivi des paiements (`Paye`, `Rembourse`), validation des montants positifs, remboursement intégral avant date limite et remboursement de surplus.
- **Documents PDF & QR Code (`PdfGenerator`, `QrCodeService`)** : ticket format carte d'embarquement (210 x 99 mm) avec souche détachable, facture location avec coordonnées chauffeur, liste des voyageurs avec compteur et encodage/vérification QR horodaté.
- **ViewModels (`LocationsViewModel`, `PaiementsViewModel`)** : exposition des commandes et statuts pour l'interface utilisateur.