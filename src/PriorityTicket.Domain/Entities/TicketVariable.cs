namespace PriorityTicket.Domain.Entities;
public class TicketVariable
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid VariableId { get; set; }
    public int Value { get; set; }
    public decimal WeightApplied { get; set; }
    public decimal CreatedAt { get; set; }
}
