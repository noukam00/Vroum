using System.IO;
using MySqlConnector;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Vroum.Utils;

/// <summary>Paramètres de connexion MySQL lus depuis config.yaml.</summary>
public sealed class DatabaseConfig
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 3306;
    public string Name { get; set; } = "vroum";
    public string User { get; set; } = "root";
    public string Password { get; set; } = string.Empty;
}

/// <summary>Paramètres de la cartographie et du suivi GPS.</summary>
public sealed class MapConfig
{
    public string Provider { get; set; } = "osm";
    public bool CacheOffline { get; set; } = true;
    public string CachePath { get; set; } = "Cache/maps";
    public int RefreshIntervalSec { get; set; } = 5;
    public double DefaultLat { get; set; } = 3.8480;
    public double DefaultLng { get; set; } = 11.5021;
    public int DefaultZoom { get; set; } = 7;
}

/// <summary>Configuration complète de l'application.</summary>
public sealed class AppConfig
{
    public DatabaseConfig Database { get; set; } = new();
    public MapConfig Map { get; set; } = new();

    /// <summary>Construit la chaîne de connexion MySQL à partir des valeurs du fichier YAML.</summary>
    public string BuildConnectionString()
    {
        var builder = new MySqlConnectionStringBuilder
        {
            Server = Database.Host,
            Port = (uint)Database.Port,
            Database = Database.Name,
            UserID = Database.User,
            Password = Database.Password,
            CharacterSet = "utf8mb4",
            ConnectionTimeout = 5,
            DefaultCommandTimeout = 15,
            AllowUserVariables = true,
            Pooling = true
        };

        return builder.ConnectionString;
    }
}

/// <summary>Chargement de la configuration externe YAML.</summary>
public static class YamlConfigLoader
{
    /// <summary>Dernière erreur rencontrée pendant la lecture du fichier.</summary>
    public static string? DerniereErreur { get; private set; }

    private static readonly IDeserializer Deserialiseur = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    /// <summary>Retourne le chemin du fichier de configuration réel, ou du modèle si le premier est absent.</summary>
    public static string ResoudreChemin()
    {
        var candidats = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Config", "config.yaml"),
            Path.Combine(AppContext.BaseDirectory, "Config", "config.yaml.example"),
            Path.Combine(Directory.GetCurrentDirectory(), "Config", "config.yaml"),
            Path.Combine(Directory.GetCurrentDirectory(), "Config", "config.yaml.example")
        };

        foreach (var chemin in candidats)
        {
            if (File.Exists(chemin))
            {
                return chemin;
            }
        }

        return candidats[0];
    }

    /// <summary>Charge la configuration. Le modèle est utilisé si le fichier réel est absent.</summary>
    public static AppConfig Charger(string? chemin = null)
    {
        DerniereErreur = null;
        var fichier = chemin ?? ResoudreChemin();

        if (!File.Exists(fichier))
        {
            DerniereErreur = $"Fichier de configuration introuvable : {fichier}";
            return new AppConfig();
        }

        try
        {
            var yaml = File.ReadAllText(fichier);
            var config = Deserialiseur.Deserialize<AppConfig>(yaml) ?? new AppConfig();
            Normaliser(config);
            return config;
        }
        catch (Exception ex)
        {
            DerniereErreur = $"Lecture de {Path.GetFileName(fichier)} impossible : {ex.Message}";
            return new AppConfig();
        }
    }

    private static void Normaliser(AppConfig config)
    {
        config.Database ??= new DatabaseConfig();
        config.Map ??= new MapConfig();

        if (config.Database.Port <= 0)
        {
            config.Database.Port = 3306;
        }

        if (config.Map.RefreshIntervalSec < 1)
        {
            config.Map.RefreshIntervalSec = 5;
        }

        if (config.Map.DefaultZoom is < 1 or > 19)
        {
            config.Map.DefaultZoom = 7;
        }

        if (string.IsNullOrWhiteSpace(config.Map.CachePath))
        {
            config.Map.CachePath = "Cache/maps";
        }

        config.Map.RefreshIntervalSec = Math.Clamp(config.Map.RefreshIntervalSec, 1, 3600);
    }
}
