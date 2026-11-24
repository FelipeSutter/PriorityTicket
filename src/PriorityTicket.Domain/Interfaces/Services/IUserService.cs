using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

public interface IUserService
{
    /// <summary>
    /// Cadastro. Somente um administrador autenticado pode criar outro administrador.
    /// </summary>
    Task<UserResponse> RegisterAsync(CreateUserRequest request, CurrentUser? currentUser);
    Task<UserResponse> GetByIdAsync(Guid id);
    Task<IEnumerable<UserResponse>> GetAllAsync();
    Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request, CurrentUser currentUser);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    Task<bool> DeleteAsync(Guid id, CurrentUser currentUser);
}
