using System.Data;
using Npgsql;
using Dapper;

namespace C300.Utils;

public static class Db
{
    private static string? _connectionString;

    public static void Init(string connectionString) => _connectionString = connectionString;

    private static NpgsqlConnection CreateConnection()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
            throw new InvalidOperationException("Db.Init(connectionString) has not been called.");
        return new NpgsqlConnection(_connectionString);
    }

    #region Generic queries

    public static async Task<IEnumerable<T>> QueryAsync<T>(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.QueryAsync<T>(sql, parameters);
    }

    public static async Task<IEnumerable<dynamic>> QueryAsync(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        return await QueryAsync<dynamic>(sql, parameters, cancellationToken);
    }

    public static async Task<T?> QueryFirstOrDefaultAsync<T>(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.QueryFirstOrDefaultAsync<T>(sql, parameters);
    }

    public static async Task<dynamic?> QueryFirstOrDefaultAsync(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        return await QueryFirstOrDefaultAsync<dynamic>(sql, parameters, cancellationToken);
    }

    public static async Task<T> QuerySingleAsync<T>(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<T>(sql, parameters);
    }

    public static async Task<dynamic> QuerySingleAsync(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        return await QuerySingleAsync<dynamic>(sql, parameters, cancellationToken);
    }

    #endregion

    #region Execution

    public static async Task<int> ExecuteAsync(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.ExecuteAsync(sql, parameters);
    }

    public static async Task<object?> ExecuteScalarAsync(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync(sql, parameters);
    }

    public static async Task<T?> ExecuteScalarAsync<T>(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<T>(sql, parameters);
    }

    public static async Task<T> ExecuteInTransactionAsync<T>(
        Func<NpgsqlConnection, NpgsqlTransaction, CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await work(connection, transaction, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    #endregion

    #region Transaction helpers

    public static async Task<(T result, int rowsAffected)> ExecuteTransactionalAsync<T>(
        string sql, object? parameters = null, CancellationToken cancellationToken = default)
        where T : class
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            var rows = await connection.ExecuteAsync(sql, parameters, transaction);
            var result = await connection.QuerySingleOrDefaultAsync<T>(sql, parameters, transaction);
            await transaction.CommitAsync(cancellationToken);
            return (result!, rows);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    #endregion
}
