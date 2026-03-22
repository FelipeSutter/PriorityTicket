using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar um novo comentário
/// </summary>
public class CreateCommentRequest : CommentBase
{
    public Guid TicketId { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }
}
