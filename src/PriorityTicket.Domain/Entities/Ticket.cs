using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.Entities;

/// <summary>
/// Entidade que representa a tabela tb_ticket
/// </summary>
public class Ticket
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public StatusEnum Status { get; set; }
    public PriorityLevelEnum PriorityLevel { get; set; }
    public decimal PriorityScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UserUpdatedId { get; set; }
}
