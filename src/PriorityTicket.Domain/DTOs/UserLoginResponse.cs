using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;
public class UserLoginResponse : UserBase
{
    public Guid Id { get; set; }
    public string Password { get; set; } = string.Empty;
}
