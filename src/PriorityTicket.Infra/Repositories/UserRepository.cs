namespace PriorityTicket.Infra.Repositories;

using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Repositório de usuários usando Dapper
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly IPostgresRepository _postgresRepository;
    private const string TableName = "\"user\"";

    public UserRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    /// <summary>
    /// Cria um novo usuário
    /// </summary>
    public async Task<UserResponse> CreateAsync(CreateUserRequest user)
    {
        if (user == null)
            throw new ArgumentNullException(nameof(user));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<UserResponse>(user.CreateUser());
        
        return result ?? throw new InvalidOperationException("Falha ao criar usuário.");
    }

    /// <summary>
    /// Obtém um usuário por ID
    /// </summary>
    public async Task<UserResponse?> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<UserResponse>(UserQueries.GetById(), new { Id = id });

        return result ?? throw new InvalidOperationException("Falha ao buscar por Id.");
    }

    /// <summary>
    /// Obtém um usuário por email
    /// </summary>
    public async Task<UserLoginResponse?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email é obrigatório.", nameof(email));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<UserLoginResponse>(UserQueries.GetByEmail(), new { Email = email });
        return result ?? throw new InvalidOperationException("Falha ao buscar por Email.");
    }

    /// <summary>
    /// Obtém todos os usuários
    /// </summary>
    public async Task<IEnumerable<UserResponse>> GetAllAsync()
    {
        var result = await _postgresRepository.GetAsync<UserResponse>(UserQueries.GetAll());
        return result ?? throw new InvalidOperationException("Falha ao buscar todos os usuários.");
    }

    /// <summary>
    /// Atualiza um usuário
    /// </summary>
    public async Task UpdateAsync(UpdateUserRequest user)
    {
        if (user == null)
            throw new ArgumentNullException(nameof(user));

        await _postgresRepository.UpdateAsync<UserResponse>(user.UpdateUser());
    }

    /// <summary>
    /// Deleta um usuário
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var result = await _postgresRepository.DeleteAsync<UserResponse>(UserQueries.DeleteUser(), new { Id = id });
        return result > 0;
    }

    /// <summary>
    /// Verifica se um email já existe
    /// </summary>
    public async Task<bool> EmailExistsAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email é obrigatório.", nameof(email));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<int>(UserQueries.GetEmailExistence(), new { Email = email });
        return result > 0;
    }

    /// <summary>
    /// Altera a senha de um usuário
    /// </summary>
    public async Task ChangePasswordAsync(Guid userId, string newPasswordHash)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId é obrigatório.", nameof(userId));
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentException("Senha é obrigatória.", nameof(newPasswordHash));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<UserResponse>(
            UserQueries.ChangePassword(),
            new { Id = userId, NewPasswordHash = newPasswordHash }
        );

        if (result == null)
            throw new InvalidOperationException("Falha ao alterar senha do usuário.");
    }
}
