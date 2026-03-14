namespace PriorityTicket.Domain.Bases;

/// <summary>
/// Classe base para DTO de tickets
/// </summary>
public abstract class TicketBase
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
