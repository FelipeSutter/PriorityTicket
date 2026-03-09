namespace PriorityTicket.Infra.Repositories;

using PriorityTicket.Domain.Entities;

/// <summary>
/// Contrato para o repositório de usuários
/// </summary>
public interface IUserRepository
{
    Task<User> CreateAsync(User user);
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    Task<IEnumerable<User>> GetAllAsync();
    Task<User> UpdateAsync(User user);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> EmailExistsAsync(string email);
}
