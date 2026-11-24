using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar um novo ticket. O criador é sempre o usuário do token.
/// </summary>
public class CreateTicketRequest : TicketBase
{
    /// <summary>
    /// Preenchido a partir do token JWT (qualquer valor enviado no corpo é ignorado)
    /// </summary>
    [JsonIgnore]
    public Guid UserId { get; set; }

    public List<TicketVariableDto> Variables { get; set; } = new();
}
