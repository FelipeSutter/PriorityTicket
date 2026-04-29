namespace PriorityTicket.Application.Services;

using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Serviço de aplicação para gerenciar usuários
/// </summary>
public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;

    public UserService(IUserRepository userRepository, IPasswordService passwordService)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _passwordService = passwordService ?? throw new ArgumentNullException(nameof(passwordService));
    }

    /// <summary>
    /// Registra um novo usuário
    /// </summary>
    public async Task<UserResponse> RegisterAsync(CreateUserRequest request)
    {
        // Verifica se o email já existe
        var emailExists = await _userRepository.EmailExistsAsync(request.Email);
        if (emailExists)
            throw new InvalidOperationException($"Email '{request.Email}' já está em uso.");

        // Faz hash da senha
        request.PasswordHash = _passwordService.HashPassword(request.PasswordHash);

        // Salva no repositório
        var createdUser = await _userRepository.CreateAsync(request);
        return createdUser;
    }

    /// <summary>
    /// Obtém um usuário por ID
    /// </summary>
    public async Task<UserResponse> GetByIdAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

        return user;
    }

    /// <summary>
    /// Obtém todos os usuários
    /// </summary>
    public async Task<IEnumerable<UserResponse>> GetAllAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users;
    }

    /// <summary>
    /// Atualiza um usuário
    /// </summary>
    public async Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request)
    {
        // Obtém o usuário existente
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

        // Verifica se o novo email já existe em outro usuário
        if (user.Email != request.Email)
        {
            var emailExists = await _userRepository.EmailExistsAsync(request.Email);
            if (emailExists)
                throw new InvalidOperationException($"Email '{request.Email}' já está em uso.");
        }

        // Salva as alterações
        request.Id = id;
        await _userRepository.UpdateAsync(request);

        // Atualiza as propriedades
        user.Name = request.Name;
        user.Email = request.Email;
        user.Role = request.Role;
        user.UpdatedAt = DateTime.Now;

        return user;
    }

    /// <summary>
    /// Deleta um usuário
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

        return await _userRepository.DeleteAsync(id);
    }

    /// <summary>
    /// Altera a senha de um usuário
    /// </summary>
    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        // Obtém o usuário
        var userLogin = await _userRepository.GetByEmailAsync((await _userRepository.GetByIdAsync(userId)).Email);
        if (userLogin == null)
            throw new KeyNotFoundException($"Usuário com ID '{userId}' não encontrado.");

        // Valida a senha atual
        var isPasswordValid = _passwordService.VerifyPassword(request.CurrentPassword, userLogin.PasswordHash);
        if (!isPasswordValid)
            throw new InvalidOperationException("Senha atual inválida.");

        // Faz hash da nova senha
        var newPasswordHash = _passwordService.HashPassword(request.NewPassword);

        // Atualiza a senha
        await _userRepository.ChangePasswordAsync(userId, newPasswordHash);
    }
}
