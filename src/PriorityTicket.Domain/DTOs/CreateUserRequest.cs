using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para criar um novo usuário
/// </summary>
public class CreateUserRequest : UserBase
{
    public string Password { get; set; } = string.Empty;
}
