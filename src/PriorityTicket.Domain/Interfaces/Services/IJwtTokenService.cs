using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;
public interface IJwtTokenService
{
    public string GenerateToken(UserLoginResponse userLoginResponse);
}
