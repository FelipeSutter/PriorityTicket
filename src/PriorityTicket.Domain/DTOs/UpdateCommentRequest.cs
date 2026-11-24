using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um comentário
/// </summary>
public class UpdateCommentRequest : CommentBase
{
    [JsonIgnore]
    public Guid Id { get; set; }
}
