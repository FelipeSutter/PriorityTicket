namespace PriorityTicket.Domain.Entities;

/// <summary>
/// Entidade que representa a tabela tb_ticket_variables
/// </summary>
public class TicketVariable
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid VariableId { get; set; }
    public int Value { get; set; }
    public decimal WeightApplied { get; set; }
    public DateTime CreatedAt { get; set; }
}
