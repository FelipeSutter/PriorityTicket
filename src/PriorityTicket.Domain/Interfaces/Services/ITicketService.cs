using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

public interface ITicketService
{
    Task<TicketResponse> CreateAsync(CreateTicketRequest request);
    Task<TicketResponse> GetByIdAsync(Guid id, CurrentUser currentUser);
    Task<PaginatedResponse<TicketResponse>> GetAllAsync(int page, int pageSize, TicketFilter filter);
    Task<PaginatedResponse<TicketResponse>> GetByUserIdAsync(Guid userId, int page, int pageSize, TicketFilter filter);
    Task<TicketResponse> UpdateAsync(Guid id, UpdateTicketRequest request, CurrentUser currentUser);

    /// <summary>
    /// Chamado pelo serviço hosted de priorização
    /// </summary>
    Task<TicketResponse> PrioritizeTicketAsync(Guid ticketId);
    Task<TicketResponse> ReprioritizeAsync(Guid ticketId, CurrentUser currentUser);

    /// <summary>
    /// Histórico de status do chamado (mesma regra de acesso do detalhe)
    /// </summary>
    Task<IEnumerable<TicketStatusLogResponse>> GetHistoryAsync(Guid ticketId, CurrentUser currentUser);
    Task<bool> DeleteAsync(Guid id);
}
