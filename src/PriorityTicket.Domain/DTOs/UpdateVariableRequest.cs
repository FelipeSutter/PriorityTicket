using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar uma variável
/// </summary>
public class UpdateVariableRequest : VariableBase
{
    [JsonIgnore]
    public Guid Id { get; set; }
}
