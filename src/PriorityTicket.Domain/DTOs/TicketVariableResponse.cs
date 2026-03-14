namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para resposta de ticket variable
/// </summary>
public class TicketVariableResponse
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid VariableId { get; set; }
    public string VariableName { get; set; } = string.Empty;
    public int Value { get; set; }
    public decimal WeightApplied { get; set; }
    public DateTime CreatedAt { get; set; }
}
