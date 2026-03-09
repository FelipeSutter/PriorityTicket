namespace PriorityTicket.Application.DTOs;

/// <summary>
/// DTO para resposta de login
/// </summary>
public class LoginResponse
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
