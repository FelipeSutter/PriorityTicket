using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para resposta de variável
/// </summary>
public class VariableResponse : VariableBase
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
