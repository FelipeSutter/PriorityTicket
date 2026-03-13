using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar uma variável
/// </summary>
public class UpdateVariableRequest : VariableBase
{
    public Guid Id { get; set; }
}
