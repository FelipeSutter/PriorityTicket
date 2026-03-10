using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.Bases;
public abstract class UserBase
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public RoleEnum Role { get; set; }
}
