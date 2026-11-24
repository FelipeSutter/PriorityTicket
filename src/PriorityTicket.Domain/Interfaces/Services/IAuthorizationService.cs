using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

public interface IAuthorizationService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
}
