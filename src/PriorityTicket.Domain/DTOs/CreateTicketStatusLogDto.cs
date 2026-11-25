namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar um log de status de ticket
/// </summary>
public class CreateTicketStatusLogDto
{
    public Guid TicketId { get; set; }
    public int StatusId { get; set; }

    /// <summary>
    /// Usuário que fez a mudança (null = mudança feita pelo sistema)
    /// </summary>
    public Guid? UserId { get; set; }
}
