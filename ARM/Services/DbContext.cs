using ARM.Services;
using Npgsql;
using System;
using System.Data;
using System.Threading.Tasks;
using System.Threading;

public class DbContext : IDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private bool _disposed = false;

    public DbContext(PostgresDBService postgresDBService)
    {
        // ѕолучаем готовый DataSource, а не создаем новый
        _dataSource = postgresDBService.GetDataSource();
    }
    //public NpgsqlDataSource GetDataSource() => _dataSource;


    /// <summary>
    /// ƒл€ получени€ данных в виде ридера
    /// </summary>
    public async Task<NpgsqlDataReader> ExecuteReaderAsync(string sql, params NpgsqlParameter[] parameters)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(DbContext));

        // ѕолучаем соединение из пула
        var connection = await _dataSource.OpenConnectionAsync();
        var cmd = new NpgsqlCommand(sql, connection);
        //var cmd = new NpgsqlCommand(sql, connection);
        cmd.Parameters.AddRange(parameters);

        // CommandBehavior.CloseConnection закроет connection при освобождении reader
        return await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection);
    }

    /// <summary>
    /// ƒл€ запросов, не возвращающих данных
    /// </summary>
    public async Task<int> ExecuteNonQueryAsync(string sql, params NpgsqlParameter[] parameters)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(DbContext));

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddRange(parameters);

        return await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// ƒл€ получени€ скал€рных значений
    /// </summary>
    public async Task<T?> ExecuteScalarAsync<T>(string sql, params NpgsqlParameter[] parameters)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(DbContext));

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddRange(parameters);

        var result = await cmd.ExecuteScalarAsync();

        if (result == null || result == DBNull.Value)
            return default(T?);

        return (T)Convert.ChangeType(result, typeof(T));
    }

    

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }
}


