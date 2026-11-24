namespace PriorityTicket.Domain.Entities;

/// <summary>
/// Entidade que representa a tabela tb_comments
/// </summary>
public class Comment
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid TicketId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
