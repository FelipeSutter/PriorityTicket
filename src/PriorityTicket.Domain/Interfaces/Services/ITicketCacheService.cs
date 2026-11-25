namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Cache das consultas de chamados (listagens, detalhe e histórico).
/// A implementação usa Redis quando configurado e memória local caso contrário;
/// se o cache falhar, a consulta vai direto ao banco (o cache nunca derruba a API).
/// </summary>
public interface ITicketCacheService
{
    /// <summary>
    /// Devolve o valor em cache ou executa <paramref name="factory"/> (consulta ao banco) e guarda o resultado.
    /// Resultados nulos (ex.: chamado inexistente) não são guardados.
    /// </summary>
    Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T?>> factory) where T : class;

    /// <summary>
    /// Invalida todo o cache de chamados. Deve ser chamado após qualquer gravação que altere
    /// chamados, seus nomes de usuário/variável ou o histórico de status.
    /// </summary>
    Task InvalidateAsync();
}
