namespace PriorityTicket.Domain.Interfaces.Repositories;

using PriorityTicket.Domain.DTOs;

/// <summary>
/// Contrato para o repositório de usuários
/// </summary>
public interface IUserRepository
{
    Task<UserResponse> CreateAsync(CreateUserRequest user);
    Task<UserResponse?> GetByIdAsync(Guid id);
    Task<UserLoginResponse?> GetByEmailAsync(string email);
    Task<IEnumerable<UserResponse>> GetAllAsync();
    Task UpdateAsync(UpdateUserRequest user);
    Task ChangePasswordAsync(Guid userId, string newPasswordHash);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> EmailExistsAsync(string email);
}

