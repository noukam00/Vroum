-- =============================================================================
-- PROJET VROUM — Application de gestion d'agence de voyage (C# / WPF / MySQL)
-- Script d'initialisation de la base de donnees
-- -----------------------------------------------------------------------------
-- Fichier   : Database/vroum_schema.sql
-- Auteur    : Noukam (Membre 2 — Core, Base de donnees, Securite & Architecture)
-- Branche   : Noukam-core-auth
-- SGBD      : MySQL 8.0+ (WampServer 3.3+) / MariaDB 10.4+
-- Encodage  : utf8mb4 / utf8mb4_unicode_ci
-- -----------------------------------------------------------------------------
-- Contenu de ce script :
--   1. Creation de la base vroum_db
--   2. Creation des 17 tables du modele de donnees
--   3. Cles primaires, cles etrangeres, contraintes d'integrite, index
-- -----------------------------------------------------------------------------
-- Import sous phpMyAdmin : selectionner la base vroum_db > onglet Importer >
-- choisir ce fichier > Executer.
-- En ligne de commande :
--   mysql -u root -p < Database/vroum_schema.sql
-- Le script est re-executable : il supprime les tables existantes avant de les
-- recreer (les donnees presentes sont donc perdues).
-- =============================================================================

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

CREATE DATABASE IF NOT EXISTS vroum_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE vroum_db;

-- -----------------------------------------------------------------------------
-- Suppression des tables (ordre inverse des dependances)
-- -----------------------------------------------------------------------------
DROP TABLE IF EXISTS factures;
DROP TABLE IF EXISTS paiements;
DROP TABLE IF EXISTS locations;
DROP TABLE IF EXISTS vehicules;
DROP TABLE IF EXISTS tickets;
DROP TABLE IF EXISTS voyageurs;
DROP TABLE IF EXISTS reservations;
DROP TABLE IF EXISTS clients;
DROP TABLE IF EXISTS coordonnees_gps;
DROP TABLE IF EXISTS trajets_traces;
DROP TABLE IF EXISTS departs;
DROP TABLE IF EXISTS chauffeurs;
DROP TABLE IF EXISTS bus;
DROP TABLE IF EXISTS jours_programme;
DROP TABLE IF EXISTS voyages;
DROP TABLE IF EXISTS notifications;
DROP TABLE IF EXISTS utilisateurs;

SET FOREIGN_KEY_CHECKS = 1;

-- =============================================================================
-- 1. GESTION DES UTILISATEURS ET NOTIFICATIONS
-- =============================================================================

-- -----------------------------------------------------------------------------
-- utilisateurs : comptes du personnel de l'agence (agent, comptable, admin)
-- Le mot de passe est stocke hache (VARCHAR 255) — jamais en clair.
-- -----------------------------------------------------------------------------
CREATE TABLE utilisateurs (
    id_utilisateur  INT             NOT NULL AUTO_INCREMENT,
    nom             VARCHAR(100)    NOT NULL,
    prenom          VARCHAR(100)    NOT NULL,
    email           VARCHAR(150)    NOT NULL,
    login           VARCHAR(50)     NOT NULL,
    mot_de_passe    VARCHAR(255)    NOT NULL,
    role            ENUM('agent', 'comptable', 'administrateur') NOT NULL,
    est_actif       BOOLEAN         NOT NULL DEFAULT TRUE,
    date_creation   DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_utilisateurs PRIMARY KEY (id_utilisateur),
    CONSTRAINT uq_utilisateurs_email UNIQUE (email),
    CONSTRAINT uq_utilisateurs_login UNIQUE (login)
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_utilisateurs_role ON utilisateurs (role, est_actif);

-- -----------------------------------------------------------------------------
-- notifications : centre d'alertes internes (lu / non lu)
-- -----------------------------------------------------------------------------
CREATE TABLE notifications (
    id_notification INT             NOT NULL AUTO_INCREMENT,
    id_utilisateur  INT             NOT NULL,
    titre           VARCHAR(150)    NOT NULL,
    message         TEXT            NOT NULL,
    type_alerte     ENUM('reservation', 'depart', 'location', 'systeme') NOT NULL,
    est_lue         BOOLEAN         NOT NULL DEFAULT FALSE,
    date_creation   DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_notifications PRIMARY KEY (id_notification),
    CONSTRAINT fk_notifications_utilisateur
        FOREIGN KEY (id_utilisateur) REFERENCES utilisateurs (id_utilisateur)
        ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_notifications_utilisateur_lue ON notifications (id_utilisateur, est_lue);

-- =============================================================================
-- 2. GESTION DES VOYAGES, DU TRANSPORT ET DE LA CARTOGRAPHIE (GPS)
-- =============================================================================

-- -----------------------------------------------------------------------------
-- voyages : offres commerciales de l'agence
-- Desactivation logique (est_actif) si des reservations existent.
-- -----------------------------------------------------------------------------
CREATE TABLE voyages (
    id_voyage       INT             NOT NULL AUTO_INCREMENT,
    titre           VARCHAR(150)    NOT NULL,
    destination     VARCHAR(150)    NOT NULL,
    description     TEXT            NULL,
    duree_jours     INT             NOT NULL,
    prix_base       DECIMAL(10, 2)  NOT NULL,
    est_actif       BOOLEAN         NOT NULL DEFAULT TRUE,
    date_creation   DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_voyages PRIMARY KEY (id_voyage),
    CONSTRAINT chk_voyages_duree CHECK (duree_jours > 0),
    CONSTRAINT chk_voyages_prix CHECK (prix_base >= 0)
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_voyages_actif ON voyages (est_actif);
CREATE INDEX idx_voyages_destination ON voyages (destination);

-- -----------------------------------------------------------------------------
-- jours_programme : programme jour par jour d'un voyage
-- Suppression en cascade avec le voyage.
-- -----------------------------------------------------------------------------
CREATE TABLE jours_programme (
    id_jour         INT             NOT NULL AUTO_INCREMENT,
    id_voyage       INT             NOT NULL,
    numero_jour     INT             NOT NULL,
    titre_etape     VARCHAR(150)    NOT NULL,
    description     TEXT            NOT NULL,

    CONSTRAINT pk_jours_programme PRIMARY KEY (id_jour),
    CONSTRAINT uq_jours_programme_voyage_numero UNIQUE (id_voyage, numero_jour),
    CONSTRAINT chk_jours_programme_numero CHECK (numero_jour > 0),
    CONSTRAINT fk_jours_programme_voyage
        FOREIGN KEY (id_voyage) REFERENCES voyages (id_voyage)
        ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- bus : flotte de bus affectee aux departs
-- -----------------------------------------------------------------------------
CREATE TABLE bus (
    id_bus          INT             NOT NULL AUTO_INCREMENT,
    immatriculation VARCHAR(30)     NOT NULL,
    marque          VARCHAR(100)    NOT NULL,
    modele          VARCHAR(100)    NOT NULL,
    capacite_max    INT             NOT NULL,
    etat            ENUM('disponible', 'en_service', 'maintenance') NOT NULL DEFAULT 'disponible',

    CONSTRAINT pk_bus PRIMARY KEY (id_bus),
    CONSTRAINT uq_bus_immatriculation UNIQUE (immatriculation),
    CONSTRAINT chk_bus_capacite CHECK (capacite_max > 0)
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_bus_etat ON bus (etat);

-- -----------------------------------------------------------------------------
-- chauffeurs : conducteurs des bus et des locations avec chauffeur
-- -----------------------------------------------------------------------------
CREATE TABLE chauffeurs (
    id_chauffeur    INT             NOT NULL AUTO_INCREMENT,
    nom             VARCHAR(100)    NOT NULL,
    prenom          VARCHAR(100)    NOT NULL,
    telephone       VARCHAR(30)     NOT NULL,
    numero_permis   VARCHAR(50)     NOT NULL,
    est_disponible  BOOLEAN         NOT NULL DEFAULT TRUE,

    CONSTRAINT pk_chauffeurs PRIMARY KEY (id_chauffeur),
    CONSTRAINT uq_chauffeurs_numero_permis UNIQUE (numero_permis),
    CONSTRAINT uq_chauffeurs_telephone UNIQUE (telephone)
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- departs : instances planifiees d'un voyage (date, bus, chauffeur, places)
-- Les coordonnees GPS servent au trace des trajets (GMap.NET).
-- -----------------------------------------------------------------------------
CREATE TABLE departs (
    id_depart           INT             NOT NULL AUTO_INCREMENT,
    id_voyage           INT             NOT NULL,
    id_bus              INT             NOT NULL,
    id_chauffeur        INT             NOT NULL,
    lieu_depart         VARCHAR(150)    NOT NULL,
    lieu_arrivee        VARCHAR(150)    NOT NULL,
    lat_depart          DECIMAL(10, 8)  NOT NULL,
    lon_depart          DECIMAL(11, 8)  NOT NULL,
    lat_arrivee         DECIMAL(10, 8)  NOT NULL,
    lon_arrivee         DECIMAL(11, 8)  NOT NULL,
    date_heure_depart   DATETIME        NOT NULL,
    date_heure_arrivee  DATETIME        NOT NULL,
    places_totales      INT             NOT NULL,
    places_disponibles  INT             NOT NULL,
    statut_trajet       ENUM('planifie', 'en_cours', 'termine', 'annule') NOT NULL DEFAULT 'planifie',

    CONSTRAINT pk_departs PRIMARY KEY (id_depart),
    CONSTRAINT chk_departs_dates CHECK (date_heure_arrivee > date_heure_depart),
    CONSTRAINT chk_departs_places_totales CHECK (places_totales > 0),
    CONSTRAINT chk_departs_places_disponibles
        CHECK (places_disponibles >= 0 AND places_disponibles <= places_totales),
    CONSTRAINT chk_departs_lat_depart CHECK (lat_depart BETWEEN -90 AND 90),
    CONSTRAINT chk_departs_lon_depart CHECK (lon_depart BETWEEN -180 AND 180),
    CONSTRAINT chk_departs_lat_arrivee CHECK (lat_arrivee BETWEEN -90 AND 90),
    CONSTRAINT chk_departs_lon_arrivee CHECK (lon_arrivee BETWEEN -180 AND 180),
    CONSTRAINT fk_departs_voyage
        FOREIGN KEY (id_voyage) REFERENCES voyages (id_voyage)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_departs_bus
        FOREIGN KEY (id_bus) REFERENCES bus (id_bus)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_departs_chauffeur
        FOREIGN KEY (id_chauffeur) REFERENCES chauffeurs (id_chauffeur)
        ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_departs_voyage ON departs (id_voyage, date_heure_depart);
CREATE INDEX idx_departs_date ON departs (date_heure_depart);
CREATE INDEX idx_departs_statut ON departs (statut_trajet);
CREATE INDEX idx_departs_bus ON departs (id_bus, date_heure_depart);
CREATE INDEX idx_departs_chauffeur ON departs (id_chauffeur, date_heure_depart);

-- -----------------------------------------------------------------------------
-- trajets_traces : points intermediaires du trace rouge d'un itineraire
-- -----------------------------------------------------------------------------
CREATE TABLE trajets_traces (
    id_trace        INT             NOT NULL AUTO_INCREMENT,
    id_depart       INT             NOT NULL,
    ordre_point     INT             NOT NULL,
    latitude        DECIMAL(10, 8)  NOT NULL,
    longitude       DECIMAL(11, 8)  NOT NULL,

    CONSTRAINT pk_trajets_traces PRIMARY KEY (id_trace),
    CONSTRAINT uq_trajets_traces_depart_ordre UNIQUE (id_depart, ordre_point),
    CONSTRAINT chk_trajets_traces_ordre CHECK (ordre_point > 0),
    CONSTRAINT chk_trajets_traces_latitude CHECK (latitude BETWEEN -90 AND 90),
    CONSTRAINT chk_trajets_traces_longitude CHECK (longitude BETWEEN -180 AND 180),
    CONSTRAINT fk_trajets_traces_depart
        FOREIGN KEY (id_depart) REFERENCES departs (id_depart)
        ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- coordonnees_gps : positions temps reel des bus des departs "en_cours"
-- -----------------------------------------------------------------------------
CREATE TABLE coordonnees_gps (
    id_coordonnee   INT             NOT NULL AUTO_INCREMENT,
    id_depart       INT             NOT NULL,
    id_bus          INT             NOT NULL,
    latitude        DECIMAL(10, 8)  NOT NULL,
    longitude       DECIMAL(11, 8)  NOT NULL,
    vitesse_kmh     DECIMAL(5, 2)   NOT NULL DEFAULT 0.00,
    horodatage      DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_coordonnees_gps PRIMARY KEY (id_coordonnee),
    CONSTRAINT chk_coordonnees_gps_latitude CHECK (latitude BETWEEN -90 AND 90),
    CONSTRAINT chk_coordonnees_gps_longitude CHECK (longitude BETWEEN -180 AND 180),
    CONSTRAINT chk_coordonnees_gps_vitesse CHECK (vitesse_kmh >= 0),
    CONSTRAINT fk_coordonnees_gps_depart
        FOREIGN KEY (id_depart) REFERENCES departs (id_depart)
        ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT fk_coordonnees_gps_bus
        FOREIGN KEY (id_bus) REFERENCES bus (id_bus)
        ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_coordonnees_gps_depart_horodatage ON coordonnees_gps (id_depart, horodatage);

-- =============================================================================
-- 3. GESTION DES CLIENTS, RESERVATIONS ET BILLETTERIE
-- =============================================================================

-- -----------------------------------------------------------------------------
-- clients : fiches clients tenues par les agents
-- -----------------------------------------------------------------------------
CREATE TABLE clients (
    id_client           INT             NOT NULL AUTO_INCREMENT,
    nom                 VARCHAR(100)    NOT NULL,
    prenom              VARCHAR(100)    NOT NULL,
    sexe                ENUM('M', 'F', 'Autre') NULL,
    date_naissance      DATE            NULL,
    telephone           VARCHAR(30)     NOT NULL,
    email               VARCHAR(150)    NULL,
    adresse             TEXT            NULL,
    numero_cni          VARCHAR(50)     NULL,
    date_inscription    DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_clients PRIMARY KEY (id_client),
    CONSTRAINT uq_clients_numero_cni UNIQUE (numero_cni)
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_clients_nom_prenom ON clients (nom, prenom);
CREATE INDEX idx_clients_telephone ON clients (telephone);

-- -----------------------------------------------------------------------------
-- reservations : dossier de reservation d'un client sur un depart
-- -----------------------------------------------------------------------------
CREATE TABLE reservations (
    id_reservation      INT             NOT NULL AUTO_INCREMENT,
    reference_resa      VARCHAR(30)     NOT NULL,
    id_client           INT             NOT NULL,
    id_depart           INT             NOT NULL,
    id_utilisateur      INT             NOT NULL,
    date_reservation    DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,
    nombre_voyageurs    INT             NOT NULL,
    montant_total       DECIMAL(10, 2)  NOT NULL,
    remise              DECIMAL(10, 2)  NOT NULL DEFAULT 0.00,
    statut              ENUM('en_attente', 'confirmee', 'annulee', 'terminee') NOT NULL DEFAULT 'en_attente',

    CONSTRAINT pk_reservations PRIMARY KEY (id_reservation),
    CONSTRAINT uq_reservations_reference UNIQUE (reference_resa),
    CONSTRAINT chk_reservations_nombre_voyageurs CHECK (nombre_voyageurs > 0),
    CONSTRAINT chk_reservations_montant CHECK (montant_total >= 0),
    CONSTRAINT chk_reservations_remise CHECK (remise >= 0 AND remise <= montant_total),
    CONSTRAINT fk_reservations_client
        FOREIGN KEY (id_client) REFERENCES clients (id_client)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_reservations_depart
        FOREIGN KEY (id_depart) REFERENCES departs (id_depart)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_reservations_utilisateur
        FOREIGN KEY (id_utilisateur) REFERENCES utilisateurs (id_utilisateur)
        ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_reservations_client ON reservations (id_client);
CREATE INDEX idx_reservations_depart ON reservations (id_depart);
CREATE INDEX idx_reservations_statut_date ON reservations (statut, date_reservation);

-- -----------------------------------------------------------------------------
-- voyageurs : informations individuelles des passagers d'une reservation
-- -----------------------------------------------------------------------------
CREATE TABLE voyageurs (
    id_voyageur     INT             NOT NULL AUTO_INCREMENT,
    id_reservation  INT             NOT NULL,
    nom             VARCHAR(100)    NOT NULL,
    prenom          VARCHAR(100)    NOT NULL,
    sexe            ENUM('M', 'F', 'Autre') NOT NULL,
    age             INT             NOT NULL,

    CONSTRAINT pk_voyageurs PRIMARY KEY (id_voyageur),
    CONSTRAINT chk_voyageurs_age CHECK (age >= 0 AND age <= 130),
    CONSTRAINT fk_voyageurs_reservation
        FOREIGN KEY (id_reservation) REFERENCES reservations (id_reservation)
        ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_voyageurs_reservation ON voyageurs (id_reservation);

-- -----------------------------------------------------------------------------
-- tickets : un ticket individuel par voyageur d'une reservation confirmee
-- in_valide passe a FALSE si la reservation est annulee.
-- -----------------------------------------------------------------------------
CREATE TABLE tickets (
    id_ticket       INT             NOT NULL AUTO_INCREMENT,
    numero_ticket   VARCHAR(50)     NOT NULL,
    id_reservation  INT             NOT NULL,
    id_voyageur     INT             NOT NULL,
    prix_billet     DECIMAL(10, 2)  NOT NULL,
    code_qr_data    TEXT            NOT NULL,
    date_emission   DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,
    est_valide      BOOLEAN         NOT NULL DEFAULT TRUE,

    CONSTRAINT pk_tickets PRIMARY KEY (id_ticket),
    CONSTRAINT uq_tickets_numero UNIQUE (numero_ticket),
    CONSTRAINT uq_tickets_voyageur UNIQUE (id_voyageur),
    CONSTRAINT chk_tickets_prix CHECK (prix_billet >= 0),
    CONSTRAINT fk_tickets_reservation
        FOREIGN KEY (id_reservation) REFERENCES reservations (id_reservation)
        ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT fk_tickets_voyageur
        FOREIGN KEY (id_voyageur) REFERENCES voyageurs (id_voyageur)
        ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_tickets_reservation ON tickets (id_reservation);

-- =============================================================================
-- 4. GESTION DU PARC ET DE LA LOCATION DE VEHICULES
-- =============================================================================

-- -----------------------------------------------------------------------------
-- vehicules : parc automobile propose a la location
-- -----------------------------------------------------------------------------
CREATE TABLE vehicules (
    id_vehicule     INT             NOT NULL AUTO_INCREMENT,
    immatriculation VARCHAR(30)     NOT NULL,
    type_vehicule   VARCHAR(50)     NOT NULL,
    marque          VARCHAR(100)    NOT NULL,
    modele          VARCHAR(100)    NOT NULL,
    capacite_places INT             NOT NULL,
    prix_journalier DECIMAL(10, 2)  NOT NULL,
    avec_chauffeur  BOOLEAN         NOT NULL DEFAULT FALSE,
    etat            ENUM('disponible', 'loue', 'maintenance') NOT NULL DEFAULT 'disponible',

    CONSTRAINT pk_vehicules PRIMARY KEY (id_vehicule),
    CONSTRAINT uq_vehicules_immatriculation UNIQUE (immatriculation),
    CONSTRAINT chk_vehicules_capacite CHECK (capacite_places > 0),
    CONSTRAINT chk_vehicules_prix CHECK (prix_journalier >= 0)
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_vehicules_etat ON vehicules (etat);

-- -----------------------------------------------------------------------------
-- locations : contrats de location de vehicules
-- id_chauffeur NULL si location sans chauffeur.
-- -----------------------------------------------------------------------------
CREATE TABLE locations (
    id_location         INT             NOT NULL AUTO_INCREMENT,
    reference_loc       VARCHAR(30)     NOT NULL,
    id_client           INT             NOT NULL,
    id_vehicule         INT             NOT NULL,
    id_chauffeur        INT             NULL,
    id_utilisateur      INT             NOT NULL,
    date_debut          DATETIME        NOT NULL,
    date_fin_prevue     DATETIME        NOT NULL,
    date_retour_reelle  DATETIME        NULL,
    montant_total       DECIMAL(10, 2)  NOT NULL,
    montant_caution     DECIMAL(10, 2)  NOT NULL,
    caution_restituee   BOOLEAN         NOT NULL DEFAULT FALSE,
    statut              ENUM('demandee', 'validee', 'en_cours', 'terminee', 'annulee') NOT NULL DEFAULT 'demandee',

    CONSTRAINT pk_locations PRIMARY KEY (id_location),
    CONSTRAINT uq_locations_reference UNIQUE (reference_loc),
    CONSTRAINT chk_locations_dates CHECK (date_fin_prevue > date_debut),
    CONSTRAINT chk_locations_retour CHECK (date_retour_reelle IS NULL OR date_retour_reelle >= date_debut),
    CONSTRAINT chk_locations_montant CHECK (montant_total >= 0),
    CONSTRAINT chk_locations_caution CHECK (montant_caution >= 0),
    CONSTRAINT fk_locations_client
        FOREIGN KEY (id_client) REFERENCES clients (id_client)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_locations_vehicule
        FOREIGN KEY (id_vehicule) REFERENCES vehicules (id_vehicule)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_locations_chauffeur
        FOREIGN KEY (id_chauffeur) REFERENCES chauffeurs (id_chauffeur)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_locations_utilisateur
        FOREIGN KEY (id_utilisateur) REFERENCES utilisateurs (id_utilisateur)
        ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_locations_client ON locations (id_client);
CREATE INDEX idx_locations_vehicule_periode ON locations (id_vehicule, date_debut, date_fin_prevue);
CREATE INDEX idx_locations_statut ON locations (statut);

-- =============================================================================
-- 5. COMPTABILITE : PAIEMENTS, REMBOURSEMENTS ET FACTURES
-- =============================================================================

-- -----------------------------------------------------------------------------
-- paiements : reglements simules, rattaches a une reservation OU a une location
-- (les deux colonnes ne peuvent pas etre renseignees simultanement).
-- -----------------------------------------------------------------------------
CREATE TABLE paiements (
    id_paiement         INT             NOT NULL AUTO_INCREMENT,
    reference_paie      VARCHAR(30)     NOT NULL,
    id_reservation      INT             NULL,
    id_location         INT             NULL,
    id_utilisateur      INT             NOT NULL,
    montant             DECIMAL(10, 2)  NOT NULL,
    mode_paiement       ENUM('especes', 'carte_simulee', 'virement', 'mobile_money') NOT NULL,
    type_operation      ENUM('encaissement', 'remboursement_total', 'remboursement_surplus') NOT NULL,
    statut              ENUM('paye', 'rembourse') NOT NULL DEFAULT 'paye',
    date_paiement       DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,
    motif_remboursement TEXT            NULL,

    CONSTRAINT pk_paiements PRIMARY KEY (id_paiement),
    CONSTRAINT uq_paiements_reference UNIQUE (reference_paie),
    CONSTRAINT chk_paiements_montant CHECK (montant >= 0),
    -- Un paiement concerne soit une reservation, soit une location, jamais les deux
    CONSTRAINT chk_paiements_rattachement
        CHECK ((id_reservation IS NOT NULL AND id_location IS NULL)
            OR (id_reservation IS NULL AND id_location IS NOT NULL)),
    -- Motif obligatoire pour tout remboursement
    CONSTRAINT chk_paiements_motif_remboursement
        CHECK (type_operation = 'encaissement' OR motif_remboursement IS NOT NULL),
    -- ON UPDATE RESTRICT obligatoire : MySQL interdit une contrainte CHECK sur une
    -- colonne pilotee par une action referentielle (chk_paiements_rattachement).
    CONSTRAINT fk_paiements_reservation
        FOREIGN KEY (id_reservation) REFERENCES reservations (id_reservation)
        ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT fk_paiements_location
        FOREIGN KEY (id_location) REFERENCES locations (id_location)
        ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT fk_paiements_utilisateur
        FOREIGN KEY (id_utilisateur) REFERENCES utilisateurs (id_utilisateur)
        ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_paiements_reservation ON paiements (id_reservation);
CREATE INDEX idx_paiements_location ON paiements (id_location);
CREATE INDEX idx_paiements_statut_date ON paiements (statut, date_paiement);

-- -----------------------------------------------------------------------------
-- factures : une facture unique par paiement (reservation ou location)
-- -----------------------------------------------------------------------------
CREATE TABLE factures (
    id_facture      INT             NOT NULL AUTO_INCREMENT,
    numero_facture  VARCHAR(50)     NOT NULL,
    id_paiement     INT             NOT NULL,
    id_location     INT             NULL,
    id_reservation  INT             NULL,
    montant_ht      DECIMAL(10, 2)  NOT NULL,
    montant_ttc     DECIMAL(10, 2)  NOT NULL,
    code_qr_data    TEXT            NOT NULL,
    date_emission   DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_factures PRIMARY KEY (id_facture),
    CONSTRAINT uq_factures_numero UNIQUE (numero_facture),
    CONSTRAINT uq_factures_paiement UNIQUE (id_paiement),
    CONSTRAINT chk_factures_montant_ht CHECK (montant_ht >= 0),
    CONSTRAINT chk_factures_montant_ttc CHECK (montant_ttc >= montant_ht),
    CONSTRAINT fk_factures_paiement
        FOREIGN KEY (id_paiement) REFERENCES paiements (id_paiement)
        ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT fk_factures_location
        FOREIGN KEY (id_location) REFERENCES locations (id_location)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_factures_reservation
        FOREIGN KEY (id_reservation) REFERENCES reservations (id_reservation)
        ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB
  DEFAULT CHARSET = utf8mb4
  COLLATE = utf8mb4_unicode_ci;

CREATE INDEX idx_factures_location ON factures (id_location);
CREATE INDEX idx_factures_reservation ON factures (id_reservation);

-- =============================================================================
-- Verifications rapides apres import
-- =============================================================================
-- SELECT table_name FROM information_schema.tables WHERE table_schema = 'vroum_db';
-- Doit retourner 17 tables.
-- =============================================================================
