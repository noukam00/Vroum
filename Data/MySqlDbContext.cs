using System.Data;
using MySqlConnector;

namespace Vroum.Data;

/// <summary>Gestion centralisée de la connexion MySQL et des transactions.</summary>
public sealed class MySqlDbContext : IAsyncDisposable
{
    private readonly string _connectionString;
    private MySqlConnection? _connexion;
    private MySqlTransaction? _transaction;

    public MySqlDbContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <summary>Connexion courante (ouverte après appel à OuvrirAsync).</summary>
    public MySqlConnection Connexion => _connexion ??= new MySqlConnection(_connectionString);

    /// <summary>Transaction en cours, ou null si aucune transaction n'est ouverte.</summary>
    public MySqlTransaction? TransactionCourante => _transaction;

    /// <summary>Ouvre la connexion si nécessaire et la retourne.</summary>
    public async Task<MySqlConnection> OuvrirAsync(CancellationToken cancellationToken = default)
    {
        _connexion ??= new MySqlConnection(_connectionString);

        if (_connexion.State != ConnectionState.Open)
        {
            await _connexion.OpenAsync(cancellationToken);
        }

        return _connexion;
    }

    /// <summary>Démarre une transaction SQL sur la connexion courante.</summary>
    public async Task<MySqlTransaction> DemarrerTransactionAsync(CancellationToken cancellationToken = default)
    {
        var connexion = await OuvrirAsync(cancellationToken);
        _transaction = await connexion.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        return _transaction;
    }

    /// <summary>Valide la transaction en cours.</summary>
    public async Task ValiderAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    /// <summary>Annule la transaction en cours.</summary>
    public async Task AnnulerAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        try
        {
            await _transaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    /// <summary>Exécute une commande SQL et retourne la première colonne de la première ligne.</summary>
    public async Task<object?> ExecuterScalaireAsync(string sql, CancellationToken cancellationToken = default, params MySqlParameter[] parametres)
    {
        var connexion = await OuvrirAsync(cancellationToken);
        await using var commande = new MySqlCommand(sql, connexion, _transaction);
        commande.Parameters.AddRange(parametres);
        return await commande.ExecuteScalarAsync(cancellationToken);
    }

    /// <summary>Exécute une commande SQL et retourne le nombre de lignes affectées.</summary>
    public async Task<int> ExecuterAsync(string sql, CancellationToken cancellationToken = default, params MySqlParameter[] parametres)
    {
        var connexion = await OuvrirAsync(cancellationToken);
        await using var commande = new MySqlCommand(sql, connexion, _transaction);
        commande.Parameters.AddRange(parametres);
        return await commande.ExecuteNonQueryAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await AnnulerAsync();

        if (_connexion is not null)
        {
            await _connexion.DisposeAsync();
            _connexion = null;
        }
    }
}
