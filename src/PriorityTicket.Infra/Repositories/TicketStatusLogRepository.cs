using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Entities;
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
    /// Cria um novo log de alteração de status de ticket
    /// </summary>
    public async Task CreateAsync(CreateTicketStatusLogDto log)
    {
        if (log == null)
            throw new ArgumentNullException(nameof(log));

        if (log.TicketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(log));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<TicketStatusLog>(TicketStatusLogQueries.CreateTicketStatusLog(log));

        if (result == null)
            throw new InvalidOperationException("Falha ao criar log de status do ticket.");
    }
}
