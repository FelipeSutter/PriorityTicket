namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar ticket variables em lote
/// </summary>
public class CreateTicketVariableDto
{
    public Guid TicketId { get; set; }
    public Guid VariableId { get; set; }
    public int Value { get; set; }
    public decimal Weight { get; set; }
}
