namespace PriorityTicket.Application.Services;

using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Serviço de aplicação para gerenciar usuários
/// </summary>
public class UserService : IUserService // Colocar interface da UserService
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
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Nome é obrigatório.", nameof(request.Name));
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("Email é obrigatório.", nameof(request.Email));
        if (string.IsNullOrWhiteSpace(request.PasswordHash))
            throw new ArgumentException("Senha é obrigatória.", nameof(request.PasswordHash));

        // Verifica se o email já existe
        var emailExists = await _userRepository.EmailExistsAsync(request.Email);
        if (emailExists)
            throw new InvalidOperationException($"Email '{request.Email}' já está em uso.");

        // Faz hash da senha
        request.PasswordHash = _passwordService.HashPassword(request.PasswordHash); // Substitui a senha original pela hash para evitar exposição acidental

        // Salva no repositório
        var createdUser = await _userRepository.CreateAsync(request);
        return createdUser;
    }

    /// <summary>
    /// Obtém um usuário por ID
    /// </summary>
    public async Task<UserResponse> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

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
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));
        if (request == null)
            throw new ArgumentNullException(nameof(request));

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
        request.Id = id; // Garante que o ID do request seja o mesmo do usuário a ser atualizado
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
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

        return await _userRepository.DeleteAsync(id);
    }
}
