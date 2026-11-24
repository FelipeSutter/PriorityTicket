using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

public interface ITicketVariableRepository
{
    Task<IEnumerable<TicketVariableResponse>> CreateBatchAsync(IEnumerable<CreateTicketVariableDto> ticketVariables);
    Task<IEnumerable<TicketVariableResponse>> GetByTicketIdAsync(Guid ticketId);
    Task<IEnumerable<TicketVariableResponse>> GetByTicketIdsAsync(IEnumerable<Guid> ticketIds);
    Task<bool> DeleteByTicketIdAsync(Guid ticketId);
}
