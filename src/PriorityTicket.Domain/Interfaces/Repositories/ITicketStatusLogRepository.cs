using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

public interface ITicketStatusLogRepository
{
    /// <summary>
    /// Encerra o log do status atual (ended_at) e cria o log do novo status
    /// </summary>
    Task CreateAsync(CreateTicketStatusLogDto log);
}
