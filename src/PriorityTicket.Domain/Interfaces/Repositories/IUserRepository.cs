using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

public interface IUserRepository
{
    Task<UserResponse> CreateAsync(CreateUserRequest user);
    Task<UserResponse?> GetByIdAsync(Guid id);
    Task<UserLoginResponse?> GetByEmailAsync(string email);
    Task<UserLoginResponse?> GetLoginByIdAsync(Guid id);
    Task<IEnumerable<UserResponse>> GetAllAsync();
    Task UpdateAsync(UpdateUserRequest user);
    Task ChangePasswordAsync(Guid userId, string newPasswordHash);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> EmailExistsAsync(string email);
}
