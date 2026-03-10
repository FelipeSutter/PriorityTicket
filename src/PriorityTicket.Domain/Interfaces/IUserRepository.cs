namespace PriorityTicket.Infra.Repositories;

using PriorityTicket.Domain.DTOs;

/// <summary>
/// Contrato para o repositório de usuários
/// </summary>
public interface IUserRepository
{
    Task<UserResponse> CreateAsync(CreateUserRequest user);
    Task<UserResponse?> GetByIdAsync(Guid id);
    Task<UserResponse?> GetByEmailAsync(string email);
    Task<IEnumerable<UserResponse>> GetAllAsync();
    Task UpdateAsync(UpdateUserRequest user);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> EmailExistsAsync(string email);
}
