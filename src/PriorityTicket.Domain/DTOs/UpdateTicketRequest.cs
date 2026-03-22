using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um ticket
/// </summary>
public class UpdateTicketRequest : TicketBase
{
    [JsonIgnore]
    public Guid Id { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }
    public int Status { get; set; }

}
