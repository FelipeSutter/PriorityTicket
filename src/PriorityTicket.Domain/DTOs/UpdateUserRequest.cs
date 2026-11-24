using PriorityTicket.Domain.Enums;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um usuário.
/// Role é opcional: quando não informada, a role atual é mantida.
/// Somente administradores podem alterar a role.
/// </summary>
public class UpdateUserRequest
{
    [JsonIgnore]
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public RoleEnum? Role { get; set; }
}
