namespace PriorityTicket.Application.DTOs;

/// <summary>
/// DTO para criar um novo usuário
/// </summary>
public class CreateUserRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int Role { get; set; }
}
