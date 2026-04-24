using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Contrato para o serviço de aplicação de tickets
/// </summary>
public interface ITicketService
{
    Task<TicketResponse> CreateAsync(CreateTicketRequest request);
    Task<TicketResponse> GetByIdAsync(Guid id);
    Task<PaginatedResponse<TicketResponse>> GetAllAsync(int page = 1, int pageSize = 10);
    Task<PaginatedResponse<TicketResponse>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10);
    Task<TicketResponse> UpdateAsync(Guid id, UpdateTicketRequest request);
    Task<TicketResponse> PrioritizeTicketAsync(TicketResponse ticketResponse);
    Task<TicketResponse> ReprioritizeAsync(Guid ticketId);
    Task<bool> DeleteAsync(Guid id);
}

