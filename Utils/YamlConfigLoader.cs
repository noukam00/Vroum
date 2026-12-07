using System;
using System.IO;
using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Vroum.Utils
{
    /// <summary>
    /// Paramètres de connexion MySQL, section <c>database</c> de Config/config.yaml.
    /// </summary>
    public sealed class DatabaseConfig
    {
        /// <summary>Hôte du serveur MySQL ("127.0.0.1", "localhost" ou IP en réseau).</summary>
        public string Host { get; set; } = "127.0.0.1";

        /// <summary>Port d'écoute MySQL (3306 par défaut sous WampServer).</summary>
        public uint Port { get; set; } = 3306;

        /// <summary>Nom de la base de données (vroum_db).</summary>
        public string Name { get; set; } = "vroum_db";

        /// <summary>Utilisateur MySQL.</summary>
        public string Username { get; set; } = "root";

        /// <summary>Mot de passe MySQL (vide par défaut sous WampServer).</summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>Jeu de caractères de la connexion (utf8mb4).</summary>
        public string Charset { get; set; } = "utf8mb4";
    }

    /// <summary>
    /// Paramètres cartographiques, section <c>map</c> de Config/config.yaml.
    /// </summary>
    public sealed class MapConfig
    {
        /// <summary>Fournisseur de tuiles (GMap.NET / OpenStreetMap).</summary>
        public string Provider { get; set; } = "OpenStreetMap";

        /// <summary>Active la mise en cache locale des tuiles.</summary>
        public bool CacheOffline { get; set; } = true;

        /// <summary>Intervalle de rafraîchissement du suivi GPS, en secondes.</summary>
        public int RefreshIntervalSec { get; set; } = 5;
    }

    /// <summary>
    /// Contenu complet de Config/config.yaml.
    /// </summary>
    public sealed class AppConfig
    {
        /// <summary>Section <c>database</c>.</summary>
        public DatabaseConfig Database { get; set; } = new DatabaseConfig();

        /// <summary>Section <c>map</c>.</summary>
        public MapConfig Map { get; set; } = new MapConfig();

        /// <summary>
        /// Génère dynamiquement la chaîne de connexion MySQL à partir des valeurs du YAML.
        /// </summary>
        public string BuildMySqlConnectionString()
        {
            // CharSet est accepté par MySql.Data comme par MySqlConnector.
            return string.Concat(
                "Server=", EscapeValue(Database.Host), ";",
                "Port=", Database.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), ";",
                "Database=", EscapeValue(Database.Name), ";",
                "Uid=", EscapeValue(Database.Username), ";",
                "Pwd=", EscapeValue(Database.Password), ";",
                "Charset=", EscapeValue(Database.Charset), ";");
        }

        /// <summary>
        /// Échappe une valeur de chaîne de connexion : entre guillemets doubles si elle
        /// contient un caractère sensible (";" , "'", '"', espace), avec "\" et '"' échappés.
        /// </summary>
        private static string EscapeValue(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (value.IndexOfAny(new[] { ';', '\'', '"', ' ', '=' }) < 0)
            {
                return value;
            }

            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }

    /// <summary>
    /// Charge la configuration externe YAML de l'application (Config/config.yaml)
    /// et expose la chaîne de connexion MySQL construite à partir de celle-ci.
    /// </summary>
    public static class YamlConfigLoader
    {
        /// <summary>Dossier de configuration, relatif à l'exécutable.</summary>
        public const string ConfigFolder = "Config";

        /// <summary>Nom du fichier de configuration réel (ignoré par Git).</summary>
        public const string ConfigFileName = "config.yaml";

        /// <summary>Nom du fichier modèle versionné.</summary>
        public const string ExampleFileName = "config.yaml.example";

        private static readonly object SyncRoot = new object();
        private static AppConfig? _current;

        /// <summary>
        /// Configuration chargée une seule fois pour le processus (lue au démarrage).
        /// </summary>
        /// <exception cref="InvalidOperationException">Fichier absent ou invalide.</exception>
        public static AppConfig Current
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_current == null)
                    {
                        _current = Load();
                    }

                    return _current;
                }
            }
        }

        /// <summary>
        /// Chaîne de connexion MySQL construite dynamiquement depuis Config/config.yaml.
        /// </summary>
        public static string ConnectionString
        {
            get { return Current.BuildMySqlConnectionString(); }
        }

        /// <summary>
        /// Charge <paramref name="configPath"/>, ou Config/config.yaml à côté de l'exécutable.
        /// </summary>
        /// <param name="configPath">Chemin explicite (tests, outillage).</param>
        /// <exception cref="InvalidOperationException">Fichier introuvable ou contenu invalide.</exception>
        public static AppConfig Load(string? configPath = null)
        {
            string path = configPath ?? ResolveConfigPath();

            if (!File.Exists(path))
            {
                throw new InvalidOperationException(string.Format(
                    "Fichier de configuration introuvable : {0}" + Environment.NewLine +
                    "Copiez {1} vers {2} puis adaptez les paramètres de connexion MySQL.",
                    path,
                    Path.Combine(ConfigFolder, ExampleFileName),
                    Path.Combine(ConfigFolder, ConfigFileName)));
            }

            string yaml;
            try
            {
                yaml = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException(
                    "Impossible de lire le fichier de configuration : " + path, ex);
            }

            IDeserializer deserializer = new DeserializerBuilder()
                .WithNamingConvention(UnderscoredNamingConvention.Instance)
                .IgnoreUnmatchedProperties()
                .Build();

            AppConfig? config;
            try
            {
                config = deserializer.Deserialize<AppConfig>(yaml);
            }
            catch (YamlException ex)
            {
                throw new InvalidOperationException(string.Format(
                    "Le fichier de configuration {0} est invalide (ligne {1}, colonne {2}) : {3}",
                    path, ex.Start.Line, ex.Start.Column, ex.Message), ex);
            }

            if (config == null)
            {
                throw new InvalidOperationException(string.Format(
                    "Le fichier de configuration {0} est vide ou ne contient aucune donnée.", path));
            }

            config.Validate(path);

            lock (SyncRoot)
            {
                _current = config;
            }

            return config;
        }

        /// <summary>
        /// Force la relecture du fichier lors du prochain accès à <see cref="Current"/>.
        /// </summary>
        public static void Reset()
        {
            lock (SyncRoot)
            {
                _current = null;
            }
        }

        /// <summary>
        /// Chemin absolu de Config/config.yaml : à côté de l'exécutable, sinon répertoire courant.
        /// </summary>
        public static string ResolveConfigPath()
        {
            string basePath = Path.Combine(AppContext.BaseDirectory, ConfigFolder, ConfigFileName);

            if (File.Exists(basePath))
            {
                return basePath;
            }

            string workingPath = Path.Combine(Directory.GetCurrentDirectory(), ConfigFolder, ConfigFileName);
            return File.Exists(workingPath) ? workingPath : basePath;
        }

        private static void Validate(this AppConfig config, string path)
        {
            if (config.Database == null)
            {
                throw new InvalidOperationException(string.Format(
                    "Section 'database' absente du fichier de configuration {0}.", path));
            }

            if (string.IsNullOrWhiteSpace(config.Database.Host))
            {
                throw new InvalidOperationException(string.Format(
                    "Paramètre 'database.host' manquant dans {0}.", path));
            }

            if (config.Database.Port < 1 || config.Database.Port > 65535)
            {
                throw new InvalidOperationException(string.Format(
                    "Paramètre 'database.port' invalide dans {0} : {1} (attendu 1..65535).",
                    path, config.Database.Port));
            }

            if (string.IsNullOrWhiteSpace(config.Database.Name))
            {
                throw new InvalidOperationException(string.Format(
                    "Paramètre 'database.name' manquant dans {0}.", path));
            }

            if (string.IsNullOrWhiteSpace(config.Database.Username))
            {
                throw new InvalidOperationException(string.Format(
                    "Paramètre 'database.username' manquant dans {0}.", path));
            }

            if (string.IsNullOrWhiteSpace(config.Database.Charset))
            {
                config.Database.Charset = "utf8mb4";
            }

            config.Map ??= new MapConfig();

            if (config.Map.RefreshIntervalSec < 1)
            {
                throw new InvalidOperationException(string.Format(
                    "Paramètre 'map.refresh_interval_sec' invalide dans {0} : {1} (attendu >= 1).",
                    path, config.Map.RefreshIntervalSec));
            }
        }
    }
}
