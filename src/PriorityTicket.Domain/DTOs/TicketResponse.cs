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
    public StatusEnum Status { get; set; }
    public PriorityLevelEnum PriorityLevel { get; set; }
    public decimal? PriorityScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid? UserUpdatedId { get; set; }
    public List<TicketVariableResponse> Variables { get; set; } = new();
}
