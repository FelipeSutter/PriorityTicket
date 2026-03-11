using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;
public interface IPasswordService
{
    public string HashPassword(string password);
    public bool VerifyPassword(string password, string hash);
}
