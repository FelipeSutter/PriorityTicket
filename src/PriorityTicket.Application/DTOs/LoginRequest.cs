namespace PriorityTicket.Application.DTOs;

/// <summary>
/// DTO para login de usuário
/// </summary>
public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
