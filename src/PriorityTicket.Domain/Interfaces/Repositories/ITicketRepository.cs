using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.Interfaces.Repositories;

/// <summary>
/// Contrato para o repositório de tickets
/// </summary>
public interface ITicketRepository
{
    Task<TicketResponse> CreateAsync(CreateTicketRequest ticket);
    Task<TicketResponse?> GetByIdAsync(Guid id);
    Task<PaginatedResponse<TicketResponse>> GetAllAsync(int page, int pageSize);
    Task<PaginatedResponse<TicketResponse>> GetByUserIdAsync(Guid userId, int page, int pageSize);
    Task UpdateAsync(UpdateTicketRequest ticket);
    Task UpdateStatusAsync(Guid ticketId, StatusEnum status, Guid? userUpdatedId = null);
    Task UpdatePriorityAsync(Guid ticketId, PriorityLevelEnum priorityLevel, decimal priorityScore, StatusEnum status);
    Task<bool> DeleteAsync(Guid id);
}
