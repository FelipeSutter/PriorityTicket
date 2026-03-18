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
    /// Cria uma nova variável para um ticket
    /// </summary>
    public async Task<TicketVariableResponse> CreateAsync(Guid ticketId, Guid variableId, int value, decimal weightApplied)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));
        if (variableId == Guid.Empty)
            throw new ArgumentException("VariableId é obrigatório.", nameof(variableId));
        if (value < 1 || value > 5)
            throw new ArgumentException("Valor deve estar entre 1 e 5.", nameof(value));
        if (weightApplied < 0 || weightApplied > 1)
            throw new ArgumentException("Peso aplicado deve estar entre 0 e 1.", nameof(weightApplied));

        var query = TicketVariableQueries.CreateTicketVariable(ticketId, variableId, value, weightApplied);
        var result = await _postgresRepository.QueryFirstOrDefaultAsync<TicketVariableResponse>(query);

        return result ?? throw new InvalidOperationException("Falha ao criar variável do ticket.");
    }

    /// <summary>
    /// Cria múltiplas variáveis de ticket em uma única operação
    /// </summary>
    public async Task<IEnumerable<TicketVariableResponse>> CreateBatchAsync(IEnumerable<CreateTicketVariableDto> ticketVariables)
    {
        if (ticketVariables == null || !ticketVariables.Any())
            throw new ArgumentException("Lista de variáveis é obrigatória.", nameof(ticketVariables));

        var query = TicketVariableQueries.CreateTicketVariablesBatch(ticketVariables);
        var result = await _postgresRepository.GetAsync<TicketVariableResponse>(query);

        return result ?? throw new InvalidOperationException("Falha ao criar variáveis do ticket.");
    }

    /// <summary>
    /// Obtém todas as variáveis de um ticket
    /// </summary>
    public async Task<IEnumerable<TicketVariableResponse>> GetByTicketIdAsync(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

        var result = await _postgresRepository.GetAsync<TicketVariableResponse>(
            TicketVariableQueries.GetByTicketId(),
            new { TicketId = ticketId }
        );

        return result ?? new List<TicketVariableResponse>();
    }

    /// <summary>
    /// Deleta todas as variáveis de um ticket
    /// </summary>
    public async Task<bool> DeleteByTicketIdAsync(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

        var result = await _postgresRepository.DeleteAsync<TicketVariableResponse>(
            TicketVariableQueries.DeleteByTicketId(),
            new { TicketId = ticketId }
        );

        return true;
    }
}
