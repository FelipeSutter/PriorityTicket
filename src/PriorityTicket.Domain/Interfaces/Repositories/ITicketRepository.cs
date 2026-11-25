using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.Interfaces.Repositories;

public interface ITicketRepository
{
    Task<TicketResponse> CreateAsync(CreateTicketRequest ticket);
    Task<TicketResponse?> GetByIdAsync(Guid id);

    /// <summary>
    /// Lista paginada no ranking de prioridade (nível, score e data de criação).
    /// Quando userId é informado, retorna apenas os chamados criados por esse usuário.
    /// </summary>
    Task<PaginatedResponse<TicketResponse>> GetPagedAsync(int page, int pageSize, TicketFilter filter, Guid? userId = null);
    /// <summary>
    /// Atualiza o ticket. userUpdatedId = analista responsável (null = chamado sem responsável)
    /// </summary>
    Task UpdateAsync(UpdateTicketRequest ticket, Guid? userUpdatedId);
    Task UpdatePriorityAsync(Guid ticketId, PriorityLevelEnum priorityLevel, decimal priorityScore, StatusEnum status);
    Task<bool> DeleteAsync(Guid id);
}
