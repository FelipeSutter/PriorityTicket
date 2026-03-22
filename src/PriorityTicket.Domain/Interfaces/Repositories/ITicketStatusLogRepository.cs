using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

/// <summary>
/// Contrato para o repositório de logs de status de tickets
/// </summary>
public interface ITicketStatusLogRepository
{
    Task CreateAsync(CreateTicketStatusLogDto log);
}
