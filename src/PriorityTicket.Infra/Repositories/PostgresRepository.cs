using Dapper;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Settings;

namespace PriorityTicket.Infra.Repositories;
public class PostgresRepository : IPostgresRepository
{

    private readonly IPostgresSettings _settings;

    public PostgresRepository(IPostgresSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));  
    }

    public async Task<IEnumerable<T>> GetAsync<T>(string query, object? parameters = null)
    {
        using (var connection = _settings.CreateConnection()) 
        {
            try 
            { 
                var result = await connection.QueryAsync<T>(query, parameters);
                return result;
            } 
            catch (Exception ex) 
            {
                throw new Exception($"Error executing query: {query}. Message: {ex.Message}", ex);
            }
        }
    }

    public async Task<T> QueryFirstOrDefaultAsync<T>(string query, object? parameters = null)
    {
        using (var connection = _settings.CreateConnection())
        {
            try
            {
                var result = await connection.QueryFirstOrDefaultAsync<T>(query, parameters);
                return result;
            } 
            catch (Exception ex)
            {
                throw new Exception($"Error executing query: {query}. Message: {ex.Message}", ex);
            }
        }
    }

    public async Task UpdateAsync<T>(string query, object? parameters = null)
    {
        using (var connection = _settings.CreateConnection())
        {
            try
            {
                await connection.ExecuteAsync(query, parameters);
            } 
            catch (Exception ex)
            {
                throw new Exception($"Error executing query: {query}. Message: {ex.Message}", ex);
            }
        }
    }

    public async Task<int> DeleteAsync<T>(string query, object? parameters = null)
    {
        using (var connection = _settings.CreateConnection())
        {
            try
            {
                return await connection.ExecuteAsync(query, parameters);
            } catch (Exception ex)
            {
                throw new Exception($"Error executing query: {query}. Message: {ex.Message}", ex);
            }
        }
    }
}
