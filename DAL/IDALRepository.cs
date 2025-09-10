using System.Data;

namespace DAL
{
    public interface IDapperRepository : IDisposable
    {
        Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text);
        Task<T?> QuerySingleAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text);
        Task<int> ExecuteAsync(string sql, object? parameters = null, CommandType commandType = CommandType.Text);

        IDbTransaction BeginTransaction();
        void CommitTransaction();
        void RollbackTransaction();

        Task WithTransactionAsync(Func<Task> action);
    }
}
