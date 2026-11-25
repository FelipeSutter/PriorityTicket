using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório para gerenciar variáveis de tickets
/// </summary>
public class TicketVariableRepository : ITicketVariableRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public TicketVariableRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    /// <summary>
    /// Cria as variáveis do ticket (o Dapper executa o INSERT parametrizado para cada item)
    /// </summary>
    public async Task<IEnumerable<TicketVariableResponse>> CreateBatchAsync(IEnumerable<CreateTicketVariableDto> ticketVariables)
    {
        var list = ticketVariables?.ToList() ?? new List<CreateTicketVariableDto>();
        if (list.Count == 0)
            throw new ArgumentException("Lista de variáveis é obrigatória.", nameof(ticketVariables));

        await _postgresRepository.ExecuteAsync(TicketVariableQueries.Create, list);

        return await GetByTicketIdAsync(list[0].TicketId);
    }

    public Task<IEnumerable<TicketVariableResponse>> GetByTicketIdAsync(Guid ticketId)
        => _postgresRepository.GetAsync<TicketVariableResponse>(TicketVariableQueries.GetByTicketId, new { TicketId = ticketId });

    public async Task<IEnumerable<TicketVariableResponse>> GetByTicketIdsAsync(IEnumerable<Guid> ticketIds)
    {
        var ids = ticketIds?.Distinct().ToArray() ?? Array.Empty<Guid>();
        if (ids.Length == 0)
            return Enumerable.Empty<TicketVariableResponse>();

        return await _postgresRepository.GetAsync<TicketVariableResponse>(TicketVariableQueries.GetByTicketIds, new { TicketIds = ids });
    }

    public async Task UpdateAppliedWeightsAsync(IEnumerable<(Guid TicketVariableId, decimal Weight)> weights)
    {
        var parameters = weights.Select(w => new { Id = w.TicketVariableId, w.Weight }).ToList();
        if (parameters.Count == 0)
            return;

        await _postgresRepository.ExecuteAsync(TicketVariableQueries.UpdateWeightApplied, parameters);
    }

    public async Task<bool> DeleteByTicketIdAsync(Guid ticketId)
    {
        await _postgresRepository.ExecuteAsync(TicketVariableQueries.DeleteByTicketId, new { TicketId = ticketId });
        return true;
    }
}
