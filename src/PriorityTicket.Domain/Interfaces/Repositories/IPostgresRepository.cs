namespace PriorityTicket.Domain.Interfaces.Repositories;
public interface IPostgresRepository
{
    public Task<IEnumerable<T>> GetAsync<T>(string query, object? parameters = null);
    public Task<T> QueryFirstOrDefaultAsync<T>(string query, object? parameters = null);
    public Task UpdateAsync<T>(string query, object? parameters = null);
    public Task<int> DeleteAsync<T>(string query, object? parameters = null);
}
