using PriorityTicket.Domain.Bases;
using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para resposta de ticket
/// </summary>
public class TicketResponse : TicketBase
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
    public StatusEnum Status { get; set; }
    public PriorityLevelEnum PriorityLevel { get; set; }
    public decimal PriorityScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Analista responsável (null quando ninguém assumiu ou quando o analista foi excluído)
    /// </summary>
    public Guid? UserUpdatedId { get; set; }
    public string? UserUpdatedName { get; set; }
    public string? UserUpdatedEmail { get; set; }
    public List<TicketVariableResponse> Variables { get; set; } = new();
}
