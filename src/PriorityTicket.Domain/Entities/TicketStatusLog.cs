namespace PriorityTicket.Domain.Entities;

/// <summary>
/// Entidade que representa um log de alteração de status de um ticket
/// </summary>
public class TicketStatusLog
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public int StatusId { get; set; }
    public DateTime CreatedAt { get; set; }
}
