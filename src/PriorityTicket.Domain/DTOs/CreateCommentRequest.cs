using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar um novo comentário
/// </summary>
public class CreateCommentRequest : CommentBase
{
    public Guid TicketId { get; set; }
    public Guid UserId { get; set; }
}
