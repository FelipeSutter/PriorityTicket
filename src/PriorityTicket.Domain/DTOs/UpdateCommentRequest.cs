using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um comentário
/// </summary>
public class UpdateCommentRequest : CommentBase
{
    public Guid Id { get; set; }
}
