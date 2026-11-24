using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para resposta de comentário
/// </summary>
public class CommentResponse : CommentBase
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
