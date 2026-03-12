using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar um novo usuário
/// </summary>
public class CreateUserRequest : UserBase
{
    [JsonPropertyName("Password")]
    public string PasswordHash { get; set; } = string.Empty;
}
