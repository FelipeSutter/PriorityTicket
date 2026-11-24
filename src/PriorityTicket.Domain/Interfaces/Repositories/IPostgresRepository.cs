namespace PriorityTicket.Domain.Interfaces.Repositories;

/// <summary>
/// Acesso genérico ao PostgreSQL via Dapper. Sempre use parâmetros (@Nome) nas queries.
/// </summary>
public interface IPostgresRepository
{
    Task<IEnumerable<T>> GetAsync<T>(string query, object? parameters = null);
    Task<T?> QueryFirstOrDefaultAsync<T>(string query, object? parameters = null);

    /// <summary>
    /// Executa um comando sem retorno e devolve a quantidade de linhas afetadas
    /// </summary>
    Task<int> ExecuteAsync(string query, object? parameters = null);
}
