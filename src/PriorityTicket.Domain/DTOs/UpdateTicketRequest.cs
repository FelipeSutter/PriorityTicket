using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um ticket
/// </summary>
public class UpdateTicketRequest : TicketBase
{
    public Guid Id { get; set; }
}
