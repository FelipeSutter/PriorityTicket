using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.Entities;

/// <summary>
/// Entidade que representa a tabela tb_user
/// </summary>
public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public RoleEnum Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
