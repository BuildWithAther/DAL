using System.Data;
using Dapper;
using Npgsql;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using System.Text;

namespace DAL
{
    public class DapperRepository : IDapperRepository
    {
        private readonly string _connectionString;
        private readonly string _dbType; // "SqlServer", "Postgres", "MySql"
        private readonly ILogger<DapperRepository>? _logger;
        private readonly string _logFilePath;

        private IDbConnection? _connection;
        private IDbTransaction? _transaction;

        public DapperRepository(string connectionString, string dbType, ILogger<DapperRepository>? logger = null, string? logFilePath = null)
        {
            _connectionString = connectionString;
            _dbType = dbType;
            _logger = logger;
            _logFilePath = logFilePath;
        }

        private IDbConnection CreateConnection()
        {
            return _dbType.ToLower() switch
            {
                "sqlserver" => new SqlConnection(_connectionString),
                "postgres" => new NpgsqlConnection(_connectionString),
                "mysql" => new MySqlConnection(_connectionString),
                _ => throw new NotSupportedException($"Database type '{_dbType}' is not supported.")
            };
        }

        private IDbConnection GetConnection()
        {
            if (_connection == null)
            {
                _connection = CreateConnection();
                _connection.Open();
            }
            return _connection;
        }

        public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            LogQuery(sql, parameters);
            return await GetConnection().QueryAsync<T>(sql, parameters, _transaction, commandType: commandType);
        }

        public async Task<T?> QuerySingleAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            LogQuery(sql, parameters);
            return await GetConnection().QuerySingleOrDefaultAsync<T>(sql, parameters, _transaction, commandType: commandType);
        }

        public async Task<int> ExecuteAsync(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            LogQuery(sql, parameters);
            return await GetConnection().ExecuteAsync(sql, parameters, _transaction, commandType: commandType);
        }

        public IDbTransaction BeginTransaction()
        {
            if (_connection == null)
            {
                _connection = CreateConnection();
                _connection.Open();
            }
            _transaction = _connection.BeginTransaction();
            return _transaction;
        }

        public void CommitTransaction()
        {
            _transaction?.Commit();
            _transaction?.Dispose();
            _transaction = null;
        }

        public void RollbackTransaction()
        {
            _transaction?.Rollback();
            _transaction?.Dispose();
            _transaction = null;
        }

        public async Task WithTransactionAsync(Func<Task> action)
        {
            try
            {
                BeginTransaction();
                await action();
                CommitTransaction();
            }
            catch
            {
                RollbackTransaction();
                throw;
            }
        }

        private void LogQuery(string sql, object? parameters)
        {
            string logEntry = $@"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SQL: {sql} Params: {System.Text.Json.JsonSerializer.Serialize(parameters)} --------------------";

            _logger?.LogInformation(logEntry);
            File.AppendAllText(_logFilePath, logEntry, Encoding.UTF8);
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _connection?.Dispose();
        }
    }
}
