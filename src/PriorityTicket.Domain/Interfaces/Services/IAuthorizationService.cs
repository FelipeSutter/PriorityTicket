using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;
public interface IAuthorizationService
{
    public Task<LoginResponse> LoginAsync(LoginRequest request);
}
