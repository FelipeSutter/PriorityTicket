namespace PriorityTicket.Domain.Interfaces;
public interface IPostgresRepository
{
    public Task<IEnumerable<T>> GetAsync<T>(string query);
    public Task<T> GetFirstOrDefaultAsync<T>(string query);
    public Task UpdateAsync<T>(string query);
}
