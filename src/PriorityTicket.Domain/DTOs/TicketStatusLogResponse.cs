using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// Item do histórico de status de um chamado
/// </summary>
public class TicketStatusLogResponse
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public StatusEnum Status { get; set; }

    /// <summary>
    /// Usuário que fez a mudança (null = sistema ou usuário excluído)
    /// </summary>
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }

    /// <summary>
    /// Início do status
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Fim do status (null = status atual)
    /// </summary>
    public DateTime? EndedAt { get; set; }
}
