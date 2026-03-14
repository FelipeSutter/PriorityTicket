namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para representar uma variável sendo adicionada a um ticket
/// </summary>
public class TicketVariableDto
{
    public Guid VariableId { get; set; }
    public int Value { get; set; }
}
