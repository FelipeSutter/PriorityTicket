namespace PriorityTicket.Domain.Entities;

/// <summary>
/// Entidade que representa um log de alteração de status de um ticket (tabela tb_logs)
/// </summary>
public class TicketStatusLog
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public int StatusId { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Data em que o chamado saiu deste status (null = status atual)
    /// </summary>
    public DateTime? EndedAt { get; set; }
}
