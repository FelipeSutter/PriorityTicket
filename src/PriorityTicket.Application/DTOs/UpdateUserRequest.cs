namespace PriorityTicket.Application.DTOs;

/// <summary>
/// DTO para atualizar um usuário
/// </summary>
public class UpdateUserRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Role { get; set; }
}
