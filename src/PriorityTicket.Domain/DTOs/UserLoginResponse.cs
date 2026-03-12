using PriorityTicket.Domain.Bases;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;
public class UserLoginResponse : UserBase
{
    public Guid Id { get; set; }

    [JsonPropertyName("Password")]
    public string PasswordHash { get; set; } = string.Empty;
}
