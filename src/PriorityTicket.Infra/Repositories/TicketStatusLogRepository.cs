using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório para logs de status de tickets
/// </summary>
public class TicketStatusLogRepository : ITicketStatusLogRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public TicketStatusLogRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    /// <summary>
    /// Encerra o log do status anterior (ended_at) e cria o log do novo status
    /// </summary>
    public async Task CreateAsync(CreateTicketStatusLogDto log)
    {
        ArgumentNullException.ThrowIfNull(log);

        if (log.TicketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(log));

        await _postgresRepository.ExecuteAsync(TicketStatusLogQueries.CloseCurrentAndCreate, new { log.TicketId, log.StatusId, log.UserId });
    }

    /// <summary>
    /// Histórico de status do chamado, do mais antigo para o mais recente
    /// </summary>
    public Task<IEnumerable<TicketStatusLogResponse>> GetByTicketIdAsync(Guid ticketId)
        => _postgresRepository.GetAsync<TicketStatusLogResponse>(TicketStatusLogQueries.GetByTicketId, new { TicketId = ticketId });
}
