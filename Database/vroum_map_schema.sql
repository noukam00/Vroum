-- =====================================================================
-- VROUM - Module cartographie et suivi GPS (Membre 5)
-- Tables utilisées par GpsRepository. À exécuter après vroum_schema.sql.
-- =====================================================================

CREATE TABLE IF NOT EXISTS trajet_point (
    id        INT           NOT NULL AUTO_INCREMENT,
    depart_id INT           NOT NULL,
    ordre     INT           NOT NULL DEFAULT 0,
    ville     VARCHAR(120)  NULL,
    latitude  DECIMAL(10,7) NOT NULL,
    longitude DECIMAL(10,7) NOT NULL,
    PRIMARY KEY (id),
    INDEX idx_trajet_depart (depart_id, ordre)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS position_bus (
    id            BIGINT        NOT NULL AUTO_INCREMENT,
    depart_id     INT           NOT NULL,
    latitude      DECIMAL(10,7) NOT NULL,
    longitude     DECIMAL(10,7) NOT NULL,
    vitesse_kmh   DECIMAL(6,2)  NULL,
    cap_degres    SMALLINT      NULL,
    date_position DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (id),
    INDEX idx_position_depart_date (depart_id, date_position)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Clés étrangères à activer une fois la table depart créée par le socle :
-- ALTER TABLE trajet_point ADD CONSTRAINT fk_trajet_depart FOREIGN KEY (depart_id) REFERENCES depart(id) ON DELETE CASCADE;
-- ALTER TABLE position_bus ADD CONSTRAINT fk_position_depart FOREIGN KEY (depart_id) REFERENCES depart(id) ON DELETE CASCADE;

-- =====================================================================
-- Jeu de données de démonstration (départs 1, 2 et 3)
-- =====================================================================

INSERT INTO trajet_point (depart_id, ordre, ville, latitude, longitude) VALUES
    (1, 0, 'Yaoundé',  3.8480000, 11.5021000),
    (1, 1, 'Mbalmayo', 3.5167000, 11.5000000),
    (1, 2, 'Ebolowa',  2.9000000, 11.1500000),
    (1, 3, 'Douala',   4.0511000,  9.7679000),
    (2, 0, 'Douala',   4.0511000,  9.7679000),
    (2, 1, 'Edéa',     3.8000000, 10.1333000),
    (2, 2, 'Kribi',    2.9333000,  9.9167000),
    (3, 0, 'Yaoundé',  3.8480000, 11.5021000),
    (3, 1, 'Bafia',    4.7500000, 11.2333000),
    (3, 2, 'Bafoussam',5.4667000, 10.4167000);

INSERT INTO position_bus (depart_id, latitude, longitude, vitesse_kmh, cap_degres, date_position) VALUES
    (1, 3.5167000, 11.5000000, 72.50, 210, NOW()),
    (1, 4.0100000,  9.9000000, 68.00, 240, NOW() - INTERVAL 2 MINUTE),
    (2, 3.8000000, 10.1333000, 55.00, 190, NOW());
