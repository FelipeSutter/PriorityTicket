namespace PriorityTicket.Domain.Bases;

/// <summary>
/// Classe base para DTO de comentários
/// </summary>
public abstract class CommentBase
{
    public string Content { get; set; } = string.Empty;
}
