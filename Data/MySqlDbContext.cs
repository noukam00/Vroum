using System;
using System.Data;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Vroum.Utils;

namespace Vroum.Data
{
    /// <summary>
    /// Résultat d'un test de connexion à MySQL.
    /// </summary>
    public sealed class ConnectionTestResult
    {
        public ConnectionTestResult(bool success, string message, string serverVersion, string database, TimeSpan duration)
        {
            Success = success;
            Message = message;
            ServerVersion = serverVersion;
            Database = database;
            Duration = duration;
        }

        /// <summary>Vrai si la connexion et la requête de contrôle ont réussi.</summary>
        public bool Success { get; }

        /// <summary>Message lisible (succès ou cause de l'échec).</summary>
        public string Message { get; }

        /// <summary>Version du serveur MySQL, ou "-" en cas d'échec.</summary>
        public string ServerVersion { get; }

        /// <summary>Base effectivement sélectionnée, ou "-" en cas d'échec.</summary>
        public string Database { get; }

        /// <summary>Temps total du test.</summary>
        public TimeSpan Duration { get; }
    }

    /// <summary>
    /// Contexte d'accès à la base MySQL de Vroum.
    /// Gère l'ouverture/fermeture sécurisées d'une connexion et les transactions SQL
    /// (validation / annulation automatique). Les paramètres proviennent de
    /// Config/config.yaml via <see cref="YamlConfigLoader"/>.
    /// </summary>
    public sealed class MySqlDbContext : IDisposable, IAsyncDisposable
    {
        private readonly Func<string> _connectionStringProvider;
        private string? _connectionString;
        private MySqlConnection? _connection;
        private bool _disposed;

        /// <summary>
        /// Crée le contexte à partir de Config/config.yaml (chaîne construite au premier usage).
        /// </summary>
        public MySqlDbContext()
        {
            _connectionStringProvider = () => YamlConfigLoader.ConnectionString;
        }

        /// <summary>
        /// Crée le contexte à partir d'une configuration déjà chargée.
        /// </summary>
        public MySqlDbContext(AppConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            _connectionStringProvider = config.BuildMySqlConnectionString;
        }

        /// <summary>
        /// Crée le contexte à partir d'une chaîne de connexion explicite (tests).
        /// </summary>
        public MySqlDbContext(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("La chaîne de connexion ne peut pas être vide.", nameof(connectionString));
            }

            _connectionString = connectionString;
            _connectionStringProvider = () => connectionString;
        }

        /// <summary>Chaîne de connexion MySQL effectivement utilisée.</summary>
        public string ConnectionString
        {
            get
            {
                ThrowIfDisposed();
                return _connectionString ??= _connectionStringProvider();
            }
        }

        /// <summary>État de la connexion sous-jacente.</summary>
        public ConnectionState State
        {
            get { return _connection == null ? ConnectionState.Closed : _connection.State; }
        }

        /// <summary>Vrai si une connexion est ouverte.</summary>
        public bool IsOpen
        {
            get { return _connection != null && _connection.State == ConnectionState.Open; }
        }

        /// <summary>Version du serveur MySQL (vide si non connecté).</summary>
        public string ServerVersion
        {
            get { return IsOpen ? _connection!.ServerVersion : string.Empty; }
        }

        /// <summary>Nom de la base sélectionnée (vide si non connecté).</summary>
        public string DatabaseName
        {
            get { return IsOpen ? _connection!.Database : string.Empty; }
        }

        /// <summary>
        /// Instance de connexion réutilisable (créée à la demande, sans ouverture implicite).
        /// </summary>
        public MySqlConnection Connection
        {
            get
            {
                ThrowIfDisposed();
                return _connection ??= new MySqlConnection(ConnectionString);
            }
        }

        /// <summary>
        /// Ouvre la connexion si nécessaire (idempotent).
        /// </summary>
        /// <exception cref="InvalidOperationException">Connexion impossible (serveur arrêté, identifiants, base absente).</exception>
        public void Open()
        {
            ThrowIfDisposed();

            if (IsOpen)
            {
                return;
            }

            try
            {
                // Une connexion précédemment cassée doit être recréée avant réouverture.
                if (_connection != null && _connection.State != ConnectionState.Closed)
                {
                    _connection.Close();
                }

                Connection.Open();
            }
            catch (MySqlException ex)
            {
                throw BuildConnectionException(ex);
            }
        }

        /// <summary>
        /// Ouvre la connexion de façon asynchrone si nécessaire (idempotent).
        /// </summary>
        public async Task OpenAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (IsOpen)
            {
                return;
            }

            try
            {
                if (_connection != null && _connection.State != ConnectionState.Closed)
                {
                    await _connection.CloseAsync().ConfigureAwait(false);
                }

                await Connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (MySqlException ex)
            {
                throw BuildConnectionException(ex);
            }
        }

        /// <summary>
        /// Ferme la connexion sans lever d'exception si elle est déjà fermée.
        /// </summary>
        public void Close()
        {
            if (_disposed || _connection == null)
            {
                return;
            }

            try
            {
                if (_connection.State != ConnectionState.Closed)
                {
                    _connection.Close();
                }
            }
            catch (MySqlException)
            {
                // Une fermeture qui échoue ne doit pas masquer l'erreur métier en cours.
            }
        }

        /// <summary>
        /// Ferme la connexion de façon asynchrone.
        /// </summary>
        public async Task CloseAsync()
        {
            if (_disposed || _connection == null)
            {
                return;
            }

            try
            {
                if (_connection.State != ConnectionState.Closed)
                {
                    await _connection.CloseAsync().ConfigureAwait(false);
                }
            }
            catch (MySqlException)
            {
            }
        }

        /// <summary>
        /// Démarre une transaction sur la connexion (ouverte au préalable si nécessaire).
        /// L'appelant doit la valider (<c>Commit</c>) ou l'annuler (<c>Rollback</c>).
        /// </summary>
        public MySqlTransaction BeginTransaction()
        {
            return BeginTransaction(IsolationLevel.ReadCommitted);
        }

        /// <summary>
        /// Démarre une transaction avec un niveau d'isolation explicite.
        /// </summary>
        public MySqlTransaction BeginTransaction(IsolationLevel isolationLevel)
        {
            Open();
            return Connection.BeginTransaction(isolationLevel);
        }

        /// <summary>
        /// Démarre une transaction de façon asynchrone.
        /// </summary>
        public async Task<MySqlTransaction> BeginTransactionAsync(
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
            CancellationToken cancellationToken = default)
        {
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            return await Connection.BeginTransactionAsync(isolationLevel, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Exécute <paramref name="work"/> dans une transaction : validation si tout
        /// se passe bien, annulation automatique puis propagation de l'exception sinon.
        /// </summary>
        /// <example>
        /// decimal total = db.ExecuteInTransaction((conn, tx) =>
        /// {
        ///     using var cmd = new MySqlCommand("UPDATE departs SET places_disponibles = places_disponibles - 1 WHERE id_depart = @id", conn, tx);
        ///     cmd.Parameters.AddWithValue("@id", departId);
        ///     cmd.ExecuteNonQuery();
        ///     return 1m;
        /// });
        /// </example>
        public T ExecuteInTransaction<T>(Func<MySqlConnection, MySqlTransaction, T> work)
        {
            if (work == null)
            {
                throw new ArgumentNullException(nameof(work));
            }

            using MySqlTransaction transaction = BeginTransaction();
            try
            {
                T result = work(Connection, transaction);
                transaction.Commit();
                return result;
            }
            catch
            {
                SafeRollback(transaction);
                throw;
            }
        }

        /// <summary>
        /// Version asynchrone de <see cref="ExecuteInTransaction{T}"/>.
        /// </summary>
        public async Task<T> ExecuteInTransactionAsync<T>(
            Func<MySqlConnection, MySqlTransaction, CancellationToken, Task<T>> work,
            CancellationToken cancellationToken = default)
        {
            if (work == null)
            {
                throw new ArgumentNullException(nameof(work));
            }

            await using MySqlTransaction transaction =
                await BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);

            try
            {
                T result = await work(Connection, transaction, cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return result;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (MySqlException)
                {
                }

                throw;
            }
        }

        /// <summary>
        /// Exécute une transaction sans valeur de retour.
        /// </summary>
        public void ExecuteInTransaction(Action<MySqlConnection, MySqlTransaction> work)
        {
            if (work == null)
            {
                throw new ArgumentNullException(nameof(work));
            }

            ExecuteInTransaction<object?>((conn, tx) =>
            {
                work(conn, tx);
                return null;
            });
        }

        /// <summary>
        /// Vérifie réellement la connexion : ouverture, requête <c>SELECT 1</c>, lecture
        /// de la base et de la version du serveur. Ne lève pas d'exception.
        /// </summary>
        public async Task<ConnectionTestResult> TestConnectionAsync(CancellationToken cancellationToken = default)
        {
            Stopwatch chrono = Stopwatch.StartNew();
            try
            {
                await OpenAsync(cancellationToken).ConfigureAwait(false);

                using (MySqlCommand cmd = new MySqlCommand("SELECT 1", Connection))
                {
                    cmd.CommandTimeout = 10;
                    object? value = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                    if (value == null || Convert.ToInt32(value) != 1)
                    {
                        throw new InvalidOperationException("La requête de contrôle SELECT 1 n'a pas renvoyé le résultat attendu.");
                    }
                }

                chrono.Stop();
                return new ConnectionTestResult(
                    true,
                    "Connexion à MySQL réussie.",
                    ServerVersion,
                    DatabaseName,
                    chrono.Elapsed);
            }
            catch (Exception ex)
            {
                chrono.Stop();
                return new ConnectionTestResult(false, ex.Message, "-", "-", chrono.Elapsed);
            }
            finally
            {
                await CloseAsync().ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Teste la connexion de façon synchrone.
        /// </summary>
        public ConnectionTestResult TestConnection()
        {
            return TestConnectionAsync().GetAwaiter().GetResult();
        }

        /// <summary>Libère la connexion et les ressources.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _connection?.Dispose();
            _connection = null;
        }

        /// <summary>Libère la connexion de façon asynchrone.</summary>
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (_connection != null)
            {
                await _connection.DisposeAsync().ConfigureAwait(false);
                _connection = null;
            }
        }

        /// <summary>
        /// Convertit une erreur MySQL en message actionnable pour l'utilisateur.
        /// </summary>
        private InvalidOperationException BuildConnectionException(MySqlException ex)
        {
            string hint;
            switch (ex.ErrorCode)
            {
                case MySqlErrorCode.UnableToConnectToHost:
                    hint = "Le serveur MySQL est injoignable : vérifiez que WampServer est démarré et que database.host / database.port sont corrects dans Config/config.yaml.";
                    break;
                case MySqlErrorCode.AccessDenied:
                    hint = "Identifiants MySQL refusés : vérifiez database.username et database.password dans Config/config.yaml.";
                    break;
                case MySqlErrorCode.UnknownDatabase:
                    hint = "La base est introuvable : importez Database/vroum_schema.sql (base vroum_db) ou corrigez database.name.";
                    break;
                default:
                    hint = "Échec de la connexion à MySQL.";
                    break;
            }

            return new InvalidOperationException(
                string.Format("{0} ({1}){2}Cible : {3}", hint, ex.Message, Environment.NewLine, SafeDescribeTarget()),
                ex);
        }

        /// <summary>
        /// Décrit la cible de connexion sans jamais exposer le mot de passe.
        /// </summary>
        private string SafeDescribeTarget()
        {
            try
            {
                MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder(ConnectionString);
                return string.Format("{0}:{1}/{2} (utilisateur {3})",
                    builder.Server, builder.Port, builder.Database, builder.UserID);
            }
            catch (Exception)
            {
                return "(cible inconnue)";
            }
        }

        private static void SafeRollback(MySqlTransaction transaction)
        {
            try
            {
                transaction.Rollback();
            }
            catch (MySqlException)
            {
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(MySqlDbContext));
            }
        }
    }
}
