# Vroum — Application de Gestion d'Agence de Voyage

> **Vroum, voyagez simplement.**

**Vroum** est une application **desktop Windows** développée en **C# / WPF** dédiée à la gestion complète d'une agence de voyage. Elle offre au personnel de l'agence une interface centralisée pour administrer les voyages, les départs, les réservations, les clients, la flotte de véhicules (location), les paiements, les remboursements, les statistiques d'activité ainsi que la **cartographie en temps réel des trajets et des véhicules**.

> **Mention académique :** Ce logiciel est réalisé dans un cadre pédagogique. Le module de paiement est entièrement simulé : aucune donnée bancaire réelle n'est demandée, traitée ni stockée.

## Table des matières

1. [Présentation générale](#-1-présentation-générale)

2. [Rôles et permissions](#-2-rôles-et-permissions)

3. [Fonctionnalités détaillées](#-3-fonctionnalités-détaillées)

4. [Règles de gestion](#-4-règles-de-gestion)

5. [Architecture du projet](#-5-architecture-du-projet)

6. [Prérequis et installation](#-6-prérequis-et-installation)

7. [Configuration de la base de données (WampServer & YAML)](#-7-configuration-de-la-base-de-données-wampserver--yaml)

8. [Modèle de données](#-8-modèle-de-données)

9. [Auteurs](#-9-auteurs)

## 1. Présentation générale

* **Application monolithique lourde :** Une seule application cliente Windows et une fenêtre d'authentification unique.

* **Espace unique :** L'**espace agence**, exclusivement réservé au personnel interne (les clients n'ont pas d'accès direct ; leurs dossiers sont créés et suivis par les agents).

* **Base de données centralisée :** SGBD **MySQL** hébergé via **WampServer**.

* **Sécurité par contrôle d'accès :** Authentification par rôle (`agent`, `comptable`, `administrateur`). Les droits sont strictement vérifiés dans la couche métier à chaque opération sensible (et non uniquement par le masquage d'éléments graphiques).

## 2. Rôles et permissions

| Rôle | Périmètre et droits principaux | 
| ----- | ----- | 
| **Agent** | Création et gestion des voyages, planification des départs, gestion des réservations, gestion des fiches clients, gestion des locations de véhicules, consultation de la carte et suivi GPS. | 
| **Comptable** | Suivi des paiements, édition des factures, validation et enregistrement des remboursements, accès au tableau de bord financier. | 
| **Administrateur** | Accès total à l'ensemble des modules, gestion des comptes utilisateurs (création, modification de rôle, activation/désactivation). | 

## 3. Fonctionnalités détaillées

### 3.1 Gestion des voyages et des départs

* Création, modification et désactivation d'un voyage (titre, destination, description, durée, tarif).

* Définition de l'itinéraire et du programme jour par jour.

* Planification des départs : dates et heures de départ/arrivée, affectation d'un bus et d'un chauffeur, gestion de la capacité et des places disponibles.

* **Protection des données :** Un voyage associé à des réservations existantes ne peut pas être supprimé définitivement, uniquement désactivé. Les départs complets ou passés sont automatiquement verrouillés à la réservation.

### 3.2 Gestion du transport

* Affectation d'un bus et d'un chauffeur à chaque départ programmé.

* Définition précise des trajets (lieu de départ, lieu d'arrivée, horaires).

### 3.3 Gestion des réservations

* Création d'une réservation client : sélection du départ, saisie du nombre de voyageurs et de leurs informations individuelles (nom, prénom, sexe, âge).

* Recherche et filtrage multicritères (statut, voyage, date, client).

* Validation manuelle, annulation et consultation détaillée (liste des voyageurs, état du paiement, tickets générés, itinéraire).

* Modification limitée aux informations des voyageurs (tout changement de date ou de destination nécessite une annulation suivie d'une nouvelle réservation).

* Exportation de la liste des passagers par départ aux formats **PDF** et **CSV**.

### 3.4 Génération de tickets PDF

* Génération automatique dès le passage d'une réservation au statut **« Confirmée »** (avec possibilité de réédition par l'agence).

* Émission d'un ticket individuel par voyageur doté d'un identifiant unique.

* Mise en page horizontale type carte d'embarquement (format \~210 × 99 mm) incluant une souche détachable.

* Mentions obligatoires : logo et nom de l'agence, référence de réservation, numéro du ticket, identité du voyageur (nom, prénom, sexe, âge), remise éventuelle, trajet, tarif et **QR code** embarquant les données du billet.

### 3.5 Lecteur de QR code

* Module de scan permettant de contrôler l'authenticité des tickets et des factures et d'afficher instantanément les informations liées en base de données.

### 3.6 Gestion de la clientèle

* Création, mise à jour et recherche rapide des clients.

* Consultation de la fiche client complète regroupant l'historique des réservations, des paiements et des locations de véhicules.

### 3.7 Gestion de la location de véhicules

* Administration du parc automobile : ajout, modification, retrait d'un véhicule (type, marque, capacité, tarif journalier, option avec/sans chauffeur) et suivi de son état (`disponible`, `loué`, `en maintenance`).

* Création d'un contrat de location : filtrage dynamique des véhicules disponibles sur la période souhaitée, calcul automatique du coût total et gestion d'une caution simulée.

* Cycle de vie d'une location : `demandée`, `validée`, `en cours`, `terminée`, `annulée`.

* Suivi de la remise et de la restitution du véhicule, assignation du chauffeur le cas échéant, et clôture avec restitution de la caution.

* Visualisation du planning d'occupation par véhicule.

### 3.8 Paiements, factures et remboursements

* Suivi des règlements par statut (`payé`, `remboursé`).

* Édition de factures au format **PDF** pour les locations de véhicules (détails du véhicule, identité et contact du chauffeur).

* Gestion des remboursements intégraux en cas d'annulation éligible et remboursement des trop-perçus (surplus).

### 3.9 Tableau de bord et statistiques

* Volume des réservations par période et par statut.

* Suivi du chiffre d'affaires global et par activité.

* Classement des voyages les plus demandés et calcul du taux de remplissage des départs.

* Indicateurs de performance de la flotte de location.

### 3.10 Cartographie & Suivi des véhicules en temps réel

* L'application intègre un onglet dédié **« Carte & Suivi »** propulsé par la bibliothèque libre **GMap.NET** (basée sur les tuiles gratuites **OpenStreetMap**), structuré en deux sous-onglets :
  * **Sous-onglet 1 — Tracés des trajets :** Visualisation cartographique de l'ensemble des liaisons de l'agence. Affichage des vrais itinéraires sous forme de lignes continues de couleur **rouge** reliant les coordonnées GPS du point de départ au point d'arrivée.
  * **Sous-onglet 2 — Suivi des véhicules en temps réel :** Affichage et suivi en direct sur la carte de tous les véhicules dont le trajet est actuellement **enclenché** (en cours de route), permettant aux agents de suivre l'avancement des voyages en temps réel.

### 3.11 Administration des utilisateurs

* Gestion complète des comptes du personnel (`agent`, `comptable`, `administrateur`) : création, attribution/modification des rôles, activation et suspension d'accès.

### 3.12 Système de notifications *(optionnel)*

* Centre d'alertes internes pour le personnel (confirmation/annulation de réservation, rappel de départ imminent, échéance de retour de véhicule) avec gestion de l'état lu/non lu.

## 📏 4. Règles de gestion

### Cycle de vie des réservations

| Statut | Description et impact métier | 
| ----- | ----- | 
| **En attente** | Réservation enregistrée, en attente de validation par un agent. | 
| **Confirmée** | Réservation validée par l'agence ; déclenche la génération des tickets PDF. | 
| **Annulée** | Annulée à la demande du client ; libère immédiatement les places dans le bus concerné. | 
| **Terminée** | Statut atteint une fois la date et l'heure d'arrivée du voyage dépassées. | 

### Règles fondamentales

* **Capacité et concurrence :** Il est impossible de réserver plus de places qu'il n'en reste de disponibles sur un départ. La vérification et la décrémentation des places s'exécutent au sein d'une transaction SQL atomique.

* **Politique d'annulation :** Un remboursement intégral (effectué et enregistré par l'agence) est autorisé si l'annulation intervient avant la date limite définie.

* **Intégrité des locations :** Un véhicule ne peut pas faire l'objet de deux locations sur des plages de dates qui se chevauchent, ni être loué s'il est en maintenance.

* **Géolocalisation et suivi GPS :** Seuls les départs dont le statut est « En cours » (trajet enclenché) remontent leurs coordonnées GPS dans la vue de suivi en temps réel. Les positions sont rafraîchies périodiquement depuis la base MySQL.

* **Sécurité :** Les mots de passe des utilisateurs sont systématiquement hachés avant insertion en base. Aucune empreinte ou donnée de carte bancaire n'est conservée.

## 5. Architecture du projet

Le projet suit une architecture modulaire inspirée du pattern **MVVM** (Model-View-ViewModel) permettant de séparer strictement l'interface graphique (WPF), le code métier, l'accès aux données et les modèles d'entités.

```text
Vroum/
│
├── Classes/                      # Entités et modèles de données (1 fichier par classe/hiérarchie)
│   ├── Utilisateur.cs            # Classe mère et classes filles (Agent, Comptable, Administrateur)
│   ├── Client.cs
│   ├── Voyage.cs
│   ├── JourProgramme.cs
│   ├── Depart.cs
│   ├── Bus.cs
│   ├── Chauffeur.cs
│   ├── Reservation.cs
│   ├── Voyageur.cs
│   ├── Vehicule.cs
│   ├── Location.cs
│   ├── Paiement.cs
│   ├── Facture.cs
│   ├── Ticket.cs
│   ├── Notification.cs
│   ├── CoordonneeGps.cs          # Modèle pour les coordonnées GPS (latitude, longitude, horodatage)
│   └── TrajetTrace.cs            # Modèle représentant les points de tracé d'un itinéraire
│
├── Business/                     # Couche métier et règles de gestion
│   ├── Services/
│   │   ├── AuthService.cs        # Authentification et contrôle des habilitations
│   │   ├── VoyageService.cs      # Gestion des voyages et planification des départs
│   │   ├── ReservationService.cs # Transactions de réservation et gestion des places
│   │   ├── LocationService.cs    # Calculs tarifaires et vérification des disponibilités
│   │   ├── PaiementService.cs    # Facturation et remboursements
│   │   ├── QrCodeService.cs      # Génération et décodage des QR codes
│   │   └── MapTrackingService.cs # Calcul des tracés rouges et suivi GPS des véhicules en cours
│   └── Rules/                    # Validateurs métier spécifiques
│
├── Data/                         # Couche d'accès aux données (DAL)
│   ├── MySqlDbContext.cs         # Gestion de la connexion MySQL
│   └── Repositories/             # Requêtes SQL isolées par entité
│       ├── ClientRepository.cs
│       ├── VoyageRepository.cs
│       ├── ReservationRepository.cs
│       ├── VehiculeRepository.cs
│       └── GpsRepository.cs      # Persistance et lecture des tracés et positions en temps réel
│
├── Config/                       # Fichiers de configuration externe
│   ├── config.yaml               # Paramètres réels de connexion et carte (ignoré par Git)
│   └── config.yaml.example       # Modèle de configuration versionné
│
├── ViewModels/                   # Logique de présentation (WPF DataBinding)
│   ├── MainViewModel.cs
│   ├── LoginViewModel.cs
│   ├── MapViewModel.cs           # Gestion des deux sous-onglets de carte (Tracés & Suivi en direct)
│   └── ...
│
├── Views/                        # Interfaces utilisateurs XAML (Fenêtres et UserControls)
│   ├── LoginWindow.xaml
│   ├── MainWindow.xaml
│   └── MapView.xaml              # Vue cartographique avec TabControl (Tracés / Suivi en direct)
│
├── Utils/                        # Outils transverses (Génération PDF, Parseur YAML)
│   ├── PdfGenerator.cs
│   └── YamlConfigLoader.cs
│
├── Database/                     # Scripts SQL d'initialisation et de jeu d'essai
│   └── vroum_schema.sql
│
└── App.xaml
```

## 6. Prérequis et installation

### Prérequis techniques

* **Système d'exploitation :** Windows 10 ou Windows 11 (x64).

* **Environnement de développement :** Visual Studio 2022 avec la charge de travail *Développement Desktop .NET* (.NET 6.0 / .NET 8.0 ou .NET Framework selon la cible du projet).

* **Serveur de base de données :** **WampServer** (version 3.3 ou supérieure) intégrant **MySQL** (8.0+) et **phpMyAdmin**.

* **Packages NuGet requis :**

  * `MySql.Data` ou `MySqlConnector` (connecteur MySQL pour .NET)

  * `YamlDotNet` (lecture et désérialisation du fichier `config.yaml`)

  * `GMap.NET.WinPresentation` (contrôle cartographique WPF gratuit basé sur OpenStreetMap)

  * `QuestPDF` ou `iText7` (génération des tickets et factures PDF)

  * `QRCoder` (génération des QR codes)

### Étapes d'installation

1. **Cloner le dépôt :**

   ```bash
   git clone https://github.com/noukam00/vroum.git
   cd vroum
   ```

2. **Restaurer les dépendances NuGet :**
   Ouvrir la solution `Vroum.sln` dans Visual Studio et restaurer les packages NuGet (`Projet > Restaurer les packages NuGet`).

3. **Configurer la base de données et le fichier YAML** (voir section suivante).

4. **Compiler et exécuter :**
   Lancer l'application en mode `Debug` ou `Release` (`F5`).

## 7. Configuration de la base de données (WampServer & YAML)

### 7.1 Mise en place sous WampServer

1. Démarrer **WampServer** sur la machine hôte et vérifier que l'icône dans la zone de notification est **verte** (services Apache et MySQL actifs).

2. Ouvrir **phpMyAdmin** (`http://localhost/phpmyadmin`) et se connecter (par défaut : utilisateur `root`, mot de passe vide).

3. Créer une nouvelle base de données nommée `vroum_db` avec l'interclassement `utf8mb4_unicode_ci`.

4. Sélectionner la base `vroum_db`, aller dans l'onglet **Importer**, puis charger le script SQL situé dans `Database/vroum_schema.sql` pour créer les tables et les données initiales.

> **Note pour un accès réseau (poste client distinct de la machine WampServer) :**
> Si l'application tourne sur un autre PC du réseau local que celui hébergeant WampServer :
>
> * Assurez-vous que le port `3306` est ouvert dans le pare-feu Windows de la machine WampServer.
>
> * Créez un utilisateur MySQL dédié autorisé à se connecter à distance (ex. `'vroum_user'@'%'`) plutôt que d'utiliser `root` limité à `localhost`.

### 7.2 Configuration du fichier `config.yaml`

L'application lit dynamiquement les paramètres de connexion à MySQL et de cartographie depuis le dossier `Config/`.

1. Dupliquer le fichier modèle `Config/config.yaml.example` et le renommer en `Config/config.yaml`.

2. Adapter les valeurs selon votre installation WampServer :

```yaml
# Config/config.yaml
database:
  host: "127.0.0.1"          # Utiliser "127.0.0.1" ou "localhost" en local, ou l'IP de la machine WampServer en réseau
  port: 3306                 # Port MySQL par défaut sous WampServer
  name: "vroum_db"           # Nom de la base de données créée dans phpMyAdmin
  username: "root"           # Utilisateur MySQL
  password: ""               # Mot de passe (vide par défaut sur WampServer)
  charset: "utf8mb4"

map:
  provider: "OpenStreetMap"  # Fournisseur de tuiles gratuit via GMap.NET
  cache_offline: true        # Mise en cache locale SQLite des tuiles de la carte
  refresh_interval_sec: 5    # Fréquence de rafraîchissement (en secondes) du suivi GPS en temps réel
```

> **Sécurité :** Le fichier `Config/config.yaml` est listé dans le `.gitignore` afin de ne jamais exposer vos identifiants locaux ou réseau sur le dépôt distant.

## 8. Modèle de données

L'architecture relationnelle s'articule autour des entités principales suivantes (implémentées dans le dossier `Classes/`) :

* **Gestion des accès :** `Utilisateur` (classe mère), `Agent`, `Comptable`, `Administrateur`, `Notification`

* **Offre de transport :** `Voyage`, `JourProgramme`, `Depart`, `Bus`, `Chauffeur`

* **Cartographie et suivi GPS :** `CoordonneeGps`, `TrajetTrace`

* **Réservations et billetterie :** `Client`, `Reservation`, `Voyageur`, `Ticket`

* **Location de flotte :** `Vehicule`, `Location`

* **Comptabilité :** `Paiement`, `Facture`

## 9. Auteurs

* **Équipe de développement Vroum** — *Projet académique de développement d'application desktop C# / WPF & MySQL.*
