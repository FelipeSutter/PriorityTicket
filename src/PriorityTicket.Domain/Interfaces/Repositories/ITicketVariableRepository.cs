using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

/// <summary>
/// Contrato para o repositório de ticket variables
/// </summary>
public interface ITicketVariableRepository
{
    Task<TicketVariableResponse> CreateAsync(Guid ticketId, Guid variableId, int value, decimal weightApplied);
    Task<IEnumerable<TicketVariableResponse>> CreateBatchAsync(IEnumerable<CreateTicketVariableDto> ticketVariables);
    Task<IEnumerable<TicketVariableResponse>> GetByTicketIdAsync(Guid ticketId);
    Task<bool> DeleteByTicketIdAsync(Guid ticketId);
}
