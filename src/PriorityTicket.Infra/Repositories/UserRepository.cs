using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório de usuários usando Dapper. Retorna null quando o registro não existe.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public UserRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<UserResponse>(UserQueries.Create, new
        {
            user.Name,
            user.Email,
            user.PasswordHash,
            Role = (int)user.Role
        });

        return result ?? throw new InvalidOperationException("Falha ao criar usuário.");
    }

    public Task<UserResponse?> GetByIdAsync(Guid id)
        => _postgresRepository.QueryFirstOrDefaultAsync<UserResponse>(UserQueries.GetById, new { Id = id });

    public Task<UserLoginResponse?> GetByEmailAsync(string email)
        => _postgresRepository.QueryFirstOrDefaultAsync<UserLoginResponse>(UserQueries.GetByEmail, new { Email = email });

    public Task<UserLoginResponse?> GetLoginByIdAsync(Guid id)
        => _postgresRepository.QueryFirstOrDefaultAsync<UserLoginResponse>(UserQueries.GetLoginById, new { Id = id });

    public Task<IEnumerable<UserResponse>> GetAllAsync()
        => _postgresRepository.GetAsync<UserResponse>(UserQueries.GetAll);

    public async Task UpdateAsync(UpdateUserRequest user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (user.Role is null)
            throw new ArgumentException("A role deve ser resolvida antes de atualizar o usuário.", nameof(user));

        await _postgresRepository.ExecuteAsync(UserQueries.Update, new
        {
            user.Id,
            user.Name,
            user.Email,
            Role = (int)user.Role.Value
        });
    }

    public async Task<bool> DeleteAsync(Guid id)
        => await _postgresRepository.ExecuteAsync(UserQueries.Delete, new { Id = id }) > 0;

    public async Task<bool> EmailExistsAsync(string email)
        => await _postgresRepository.QueryFirstOrDefaultAsync<int>(UserQueries.EmailExists, new { Email = email }) > 0;

    public async Task ChangePasswordAsync(Guid userId, string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentException("Senha é obrigatória.", nameof(newPasswordHash));

        var affected = await _postgresRepository.ExecuteAsync(UserQueries.ChangePassword, new { Id = userId, NewPasswordHash = newPasswordHash });
        if (affected == 0)
            throw new KeyNotFoundException($"Usuário com ID '{userId}' não encontrado.");
    }
}
