using Dapper;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Settings;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Executa queries no PostgreSQL via Dapper (uma conexão por chamada)
/// </summary>
public class PostgresRepository : IPostgresRepository
{
    private readonly IPostgresSettings _settings;

    public PostgresRepository(IPostgresSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public async Task<IEnumerable<T>> GetAsync<T>(string query, object? parameters = null)
    {
        using var connection = _settings.CreateConnection();
        return await connection.QueryAsync<T>(query, parameters);
    }

    public async Task<T?> QueryFirstOrDefaultAsync<T>(string query, object? parameters = null)
    {
        using var connection = _settings.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<T>(query, parameters);
    }

    public async Task<int> ExecuteAsync(string query, object? parameters = null)
    {
        using var connection = _settings.CreateConnection();
        return await connection.ExecuteAsync(query, parameters);
    }
}
