using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar um novo ticket
/// </summary>
public class CreateTicketRequest : TicketBase
{
    public Guid UserId { get; set; }
    public List<TicketVariableDto> Variables { get; set; } = new();
}
