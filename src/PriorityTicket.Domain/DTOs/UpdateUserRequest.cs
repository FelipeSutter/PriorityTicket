using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um usuário
/// </summary>
public class UpdateUserRequest : UserBase
{
    [JsonIgnore]
    public Guid Id { get; set; }
}